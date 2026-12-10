shader_type spatial;
render_mode cull_disabled;

uniform float north_bank = -18.0;
uniform float south_bank = -14.0;
uniform bool bent_layout = false;
uniform bool has_authored_current = false;
uniform sampler2D authored_current : source_color, filter_linear_mipmap_anisotropic, repeat_disable;
uniform vec4 deep_water : source_color = vec4(0.108, 0.288, 0.325, 1.0);
uniform vec4 current_water : source_color = vec4(0.204, 0.430, 0.442, 1.0);
uniform vec4 river_shallows : source_color = vec4(0.363, 0.486, 0.398, 1.0);
uniform vec4 foam_color : source_color = vec4(0.729, 0.835, 0.768, 1.0);

float hash21(vec2 p) {
	vec3 q = fract(vec3(p.xyx) * 0.1031);
	q += dot(q, q.yzx + 33.33);
	return fract((q.x + q.y) * q.z);
}

float river_noise(vec2 p) {
	vec2 cell = floor(p);
	vec2 t = fract(p);
	t = t * t * (3.0 - 2.0 * t);
	return mix(mix(hash21(cell), hash21(cell + vec2(1.0, 0.0)), t.x),
		mix(hash21(cell + vec2(0.0, 1.0)), hash21(cell + vec2(1.0, 1.0)), t.x), t.y);
}

float bank_profile(float x, float phase) {
	// Matches world-space section 3 of SettlementView.River.Bank().
	return 0.29 + 0.065 * sin(x * 1.4 + phase) + 0.032 * sin(x * 3.61 - phase);
}

vec3 authored_flow(float flow_x, float across_center, vec2 footprint) {
	// Two overlapping phases hide the longitudinal repeat boundary even if the
	// source image is not pixel-perfect tileable. Avoid sampling its outer trim.
	// Explicit texture gradients stay smooth across the fract discontinuity.
	float phase = fract(flow_x);
	float secondary = fract(flow_x + 0.5);
	float primary_weight = smoothstep(0.0, 0.19, min(phase, 1.0 - phase));
	vec2 base_uv = vec2(mix(0.035, 0.965, phase), across_center);
	vec2 blend_uv = vec2(mix(0.035, 0.965, secondary), across_center);
	vec2 dx = dFdx(footprint);
	vec2 dy = dFdy(footprint);
	return mix(textureGrad(authored_current, blend_uv, dx, dy).rgb,
		textureGrad(authored_current, base_uv, dx, dy).rgb, primary_weight);
}

void fragment() {
	// Independent slow-bank and faster-core translations sample the same
	// world coordinates on every plot without cross-channel time shear.
	vec2 bed = UV;
	// Bent meshes store signed bank distance and relative stream center in UV2.
	float flow_across = bent_layout ? UV2.y : bed.y;
	vec2 current = vec2(bed.x - TIME * 1.18, flow_across);
	vec2 shore_flow = vec2(bed.x - TIME * 0.43, flow_across);
	float bank_distance = max(0.0, min(bed.y - north_bank - bank_profile(bed.x, 0.54),
		south_bank - bed.y - bank_profile(bed.x, 2.13)));
	float half_wet_width = max(0.1, (south_bank - north_bank) * 0.5 - 0.29);
	float across = bank_distance / half_wet_width;
	if (bent_layout) {
		bank_distance = max(0.0, UV2.x);
		half_wet_width = max(0.1, (south_bank - north_bank) * 0.5 - 0.23657491);
		// The short sculpted shoulder has an exact distance; blend to the
		// broader center lane only where the shoulder field saturates.
		float inner_distance = max(0.0, half_wet_width - abs(flow_across));
		float toward_core = smoothstep(0.19, 0.31, bank_distance);
		across = mix(bank_distance, max(bank_distance, inner_distance), toward_core) / half_wet_width;
	}

	float core = smoothstep(0.29, 0.88, across);
	float shallow = 1.0 - smoothstep(0.06, 0.43, across);
	float pixel_width = max(fwidth(bed.x), fwidth(bed.y));
	float detail = 1.0 - smoothstep(0.035, 0.22, pixel_width);
	float sparkle_detail = 1.0 - smoothstep(0.016, 0.095, pixel_width);

	// Keep broad downstream movement readable when fine ripples fade out.
	float longitudinal = river_noise(current * vec2(0.53, 3.2));
	float patches = river_noise(current * vec2(0.88, 1.36) + vec2(2.7, -1.1));
	float ribbons = smoothstep(0.44, 0.77, longitudinal * 0.80 + patches * 0.20);
	float ambient = river_noise(bed * vec2(0.24, 1.31));
	float ripple = river_noise(current * vec2(1.40, 6.3) + vec2(longitudinal, 0.0));
	float flecks = smoothstep(0.64, 0.89, ripple) * ribbons * sparkle_detail;

	vec3 water_base = deep_water.rgb * mix(0.98, 0.77, core) * (0.93 + 0.13 * ambient);
	vec3 color = mix(water_base, current_water.rgb, 0.10 + ribbons * (0.34 + core * 0.20));
	color = mix(color, foam_color.rgb, flecks * 0.16);
	if (has_authored_current) {
		// UVs are world-anchored and continuous across chunk edges, including
		// turns. Preserve the existing bank, bed and gameplay silhouette.
		float center = bent_layout ? flow_across : bed.y - (north_bank + south_bank) * 0.5;
		float channel_width = max(0.1, south_bank - north_bank);
		float texture_x = current.x * (1.0 / 14.0);
		float texture_y = mix(0.10, 0.90, clamp(0.5 + center / channel_width, 0.0, 1.0));
		vec3 authored = authored_flow(texture_x, texture_y, vec2(texture_x * 0.93, texture_y));
		float art_weight = smoothstep(0.07, 0.59, across) * 0.72;
		color = mix(color, authored, art_weight);
	}

	float slow_silt = river_noise(shore_flow * vec2(1.8, 3.9));
	float bed_grain = river_noise(bed * vec2(5.8, 7.4));
	vec3 shallows = river_shallows.rgb * (0.91 + slow_silt * 0.16 + bed_grain * detail * 0.11);
	color = mix(color, shallows, shallow * 0.84);

	// Break foam into slow curls along the actual carved bank.
	float foam_edge = 1.0 - smoothstep(0.050, 0.14 + fwidth(bank_distance), bank_distance);
	float foam_nodes = river_noise(vec2(shore_flow.x * 2.3, shore_flow.y * 2.7));
	float break_mask = smoothstep(0.50, 0.80, foam_nodes);
	float foam = foam_edge * break_mask * (0.16 + detail * 0.41);
	color = mix(color, foam_color.rgb, foam);

	ALBEDO = color;
	ROUGHNESS = mix(0.31, 0.61, shallow) - ribbons * 0.075;
	SPECULAR = 0.26;
	EMISSION = color * 0.08;
}
