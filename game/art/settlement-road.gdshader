shader_type spatial;

varying vec2 ground_position;
varying vec3 clay_tint;

void vertex() {
	ground_position = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xz;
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
	vec3 warm_soil = clay_tint * vec3(1.085, 1.012, 0.91);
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
	ALBEDO = mix(albedo, vec3(0.61, 0.51, 0.44), chip * shoulder * detailed * 0.76);
	ROUGHNESS = 0.94;
}
