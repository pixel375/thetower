shader_type spatial;
render_mode cull_disabled;

uniform float north_bank = -18.0;
uniform float south_bank = -14.0;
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

void fragment() {
	// Retain the scene's shared position/UV contract. Time shifts only along X,
	// so the same clear water crosses every plot edge without resetting phase.
	vec2 bed = UV;
	vec2 flow = vec2(bed.x - TIME * 0.82, bed.y);
	float bank_distance = max(0.0, min(bed.y - north_bank - bank_profile(bed.x, 0.54),
		south_bank - bed.y - bank_profile(bed.x, 2.13)));
	float shallow = 1.0 - smoothstep(0.04, 0.76, bank_distance);
	float broad_flow = river_noise(flow * vec2(0.59, 2.5));
	float rill = river_noise(flow * vec2(1.1, 7.0) + vec2(broad_flow * 1.3, broad_flow));
	float shimmer = smoothstep(0.58, 0.86, rill) * smoothstep(0.25, 0.72, broad_flow);
	float detail_weight = 1.0 - smoothstep(0.025, 0.20, max(fwidth(bed.x), fwidth(bed.y)));
	float bed_grain = river_noise(bed * vec2(5.8, 7.4));
	vec3 color = mix(deep_water.rgb, current_water.rgb, broad_flow * 0.54 + shimmer * detail_weight * 0.18);
	color = mix(color, river_shallows.rgb * (0.93 + bed_grain * detail_weight * 0.14), shallow * 0.86);
	float foam_edge = 1.0 - smoothstep(0.047, 0.125 + fwidth(bank_distance), bank_distance);
	float foam_break = smoothstep(0.48, 0.78, river_noise(vec2(flow.x * 3.1, bed.y * 4.7)));
	float foam = foam_edge * foam_break * detail_weight * 0.53;
	color = mix(color, foam_color.rgb, foam);
	ALBEDO = color;
	ROUGHNESS = mix(0.26, 0.59, shallow) + 0.05 * broad_flow;
	SPECULAR = 0.29;
	EMISSION = color * 0.08;
}
