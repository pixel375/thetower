shader_type spatial;

uniform sampler2D road_surface : source_color, filter_linear_mipmap_anisotropic, repeat_enable;
uniform bool use_road_surface = false;
uniform bool paved = false;
varying vec2 ground_position;
varying vec3 clay_tint;

void vertex() {
	vec3 world = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
	ground_position = world.xz;
	// The first ramp vertices have the same shading frame as the road.
	// Ease back to the slope normals above the join.
	if (!paved) {
		float slope = smoothstep(0.0425, 0.23, world.y);
		NORMAL = normalize(mix(vec3(0.0, 1.0, 0.0), NORMAL, slope));
	}
	clay_tint = COLOR.rgb;
}

float soil_hash(vec2 p) {
	return fract(sin(dot(p, vec2(127.1, 311.7))) * 43758.5453);
}

float soil_noise(vec2 p) {
	vec2 i = floor(p);
	vec2 f = fract(p);
	vec2 u = f * f * (3.0 - 2.0 * f);
	return mix(mix(soil_hash(i), soil_hash(i + vec2(1.0, 0.0)), u.x),
		mix(soil_hash(i + vec2(0.0, 1.0)), soil_hash(i + vec2(1.0, 1.0)), u.x), u.y);
}

// Two irregular offset grains per world cell are avoided on purpose: a
// single low-frequency clay bed plus sparse larger shoulder chips reads
// as packed dirt instead of a repeating cobblestone or a noisy texture.
void fragment() {
	vec2 p = ground_position;
	float pixel = max(length(dFdx(p)), length(dFdy(p)));
	float detailed = 1.0 - smoothstep(0.018, 0.065, pixel);
	float shoulder = 1.0 - smoothstep(0.49, 0.60, clay_tint.r);
	float broad = soil_noise(p * 2.4);
	float clay = smoothstep(0.30, 0.73, soil_noise(p * 8.5));
	float grit = soil_noise(p * 23.0) - 0.5;
	float hue = dot(clay_tint, vec3(0.29, 0.57, 0.14));
	vec3 warm_soil = mix(vec3(hue), clay_tint, 0.41) * vec3(0.95, 0.98, 0.98);
	vec3 albedo = warm_soil * (0.90 + broad * 0.16 + clay * 0.14);
	albedo *= 1.0 + grit * detailed * 0.07;

	// Scatter world-anchored chips only near the shoulder, fading before
	// they would become subpixel dots. Jitter stays inside each scatter cell.
	vec2 q = p * 7.0;
	vec2 i = floor(q);
	float scatter = soil_hash(i + vec2(19.0, -27.0));
	vec2 center = vec2(0.25) + 0.5 * vec2(soil_hash(i), soil_hash(i + vec2(7.0, 53.0)));
	vec2 v = (fract(q) - center) * vec2(1.0, 1.30);
	float chip = (1.0 - smoothstep(0.15, 0.25, length(v))) * step(0.87, scatter);
	float edge = (1.0 - smoothstep(0.19, 0.32, length(v))) * step(0.87, scatter);
	albedo *= 1.0 - edge * shoulder * detailed * 0.22;
	albedo = mix(albedo, vec3(0.61, 0.51, 0.44), chip * shoulder * detailed * 0.76);
	if (use_road_surface) {
		// World coordinates are shared by every mask and bridge approach.
		// A second rotated sample softens the repeat without cell boundaries.
		vec2 uv = p / 3.0;
		vec2 diagonal = mat2(vec2(0.8, 0.6), vec2(-0.6, 0.8)) * uv;
		vec3 surface = texture(road_surface, uv).rgb;
		surface = mix(surface, texture(road_surface, diagonal * 1.37 + 0.39).rgb, 0.32);
		float ragged = grit * 0.38 + (broad - 0.5) * 0.32;
		float rim = smoothstep(0.05, 0.95, UV.x + ragged * UV.x);
		if (paved) {
			albedo = mix(surface * vec3(0.82, 0.85, 0.90),
				surface * 0.42 + vec3(0.31, 0.32, 0.30) * 0.34, rim);
		} else {
			// Preserve the worn clods and stones of the dirt reference, with
			// a cool compacted tread and a weak grass/earth shoulder.
			float detail = surface.r - 0.5;
			float wear = (broad - 0.5) * 0.11 + (clay - 0.5) * 0.035;
			vec3 tread = vec3(0.50, 0.425, 0.335) * (1.0 + detail * 0.90 + wear);
			vec3 verge = vec3(0.405, 0.400, 0.302) * (1.0 + detail * 0.66 + wear);
			albedo = mix(tread, verge, rim);
			albedo = mix(albedo, vec3(0.56, 0.49, 0.39), chip * shoulder * detailed * 0.25);
		}
	}
	ALBEDO = albedo;
	ROUGHNESS = paved && use_road_surface ? 0.88 : 0.94;
}
