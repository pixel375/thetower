shader_type spatial;

varying vec3 bank_position;
varying vec3 bank_tint;

void vertex() {
	bank_position = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
	bank_tint = COLOR.rgb;
}

float soil_hash(vec2 p) {
	return fract(sin(dot(p, vec2(123.4, 349.7))) * 43758.5453);
}

float soil_noise(vec2 p) {
	vec2 i = floor(p), f = fract(p);
	vec2 u = f * f * (3.0 - 2.0 * f);
	return mix(mix(soil_hash(i), soil_hash(i + vec2(1.0, 0.0)), u.x),
		mix(soil_hash(i + vec2(0.0, 1.0)), soil_hash(i + vec2(1.0, 1.0)), u.x), u.y);
}

void fragment() {
	// Elevation and world position make the same damp foot and mossy edge
	// meet at a chunk border regardless of the direction of either bank.
	vec2 p = bank_position.xz;
	float ripple = soil_noise(p * 8.0) - 0.5;
	float lumps = soil_noise(p * 3.8);
	float height = bank_position.y + ripple * 0.036;
	float moss = smoothstep(-0.105, -0.029, height) * (0.45 + 0.45 * lumps);
	float wet = 1.0 - smoothstep(-0.195, -0.105, height);
	vec3 clay = bank_tint * vec3(0.85, 0.80, 0.72) * (0.90 + 0.20 * lumps);
	vec3 albedo = mix(clay, vec3(0.44, 0.48, 0.29), moss);
	ALBEDO = mix(albedo, albedo * vec3(0.63, 0.70, 0.67), 0.65 * wet);
	ROUGHNESS = mix(0.96, 0.79, wet);
}
