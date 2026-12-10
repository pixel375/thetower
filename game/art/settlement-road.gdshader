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

void fragment() {
	// Broad packed-earth patches read from play distance. Close-up grit
	// fades with pixel footprint instead of flickering during camera zoom.
	vec2 ground = ground_position;
	float pixel = max(length(dFdx(ground)), length(dFdy(ground)));
	float patches = soil_noise(ground * 2.1) - 0.5;
	float grit = (soil_noise(ground * 19.0) - 0.5) * (1.0 - smoothstep(0.022, 0.062, pixel));
	float stones = smoothstep(0.70, 0.89, soil_noise(ground * 6.0));
	vec3 albedo = clay_tint * (1.0 + patches * 0.16 + grit * 0.075);
	ALBEDO = mix(albedo, vec3(0.49, 0.43, 0.32), stones * 0.15);
	ROUGHNESS = 0.94;
}
