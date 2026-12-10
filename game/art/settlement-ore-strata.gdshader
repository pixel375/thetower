shader_type spatial;

varying vec3 sample_position;
varying vec3 pigment;

void vertex() {
	sample_position = VERTEX;
	pigment = COLOR.rgb;
}

float grain_hash(vec3 p) {
	p = fract(p * vec3(0.1031, 0.1030, 0.0973));
	p += dot(p, p.yxz + 33.33);
	return fract((p.x + p.y) * p.z);
}

float veined_noise(vec3 p) {
	vec3 i = floor(p);
	vec3 f = fract(p);
	vec3 u = f * f * (3.0 - 2.0 * f);
	float a = mix(grain_hash(i), grain_hash(i + vec3(1.0, 0.0, 0.0)), u.x);
	float b = mix(grain_hash(i + vec3(0.0, 1.0, 0.0)), grain_hash(i + vec3(1.0, 1.0, 0.0)), u.x);
	float c = mix(grain_hash(i + vec3(0.0, 0.0, 1.0)), grain_hash(i + vec3(1.0, 0.0, 1.0)), u.x);
	float d = mix(grain_hash(i + vec3(0.0, 1.0, 1.0)), grain_hash(i + vec3(1.0, 1.0, 1.0)), u.x);
	return mix(mix(a, b, u.y), mix(c, d, u.y), u.z);
}

void fragment() {
	// Object-space grain stays continuous across modeled facets, stable
	// while the camera moves, and fades before it can shimmer at play scale.
	vec3 p = sample_position * vec3(10.0, 22.0, 12.0);
	float footprint = max(length(dFdx(p)), length(dFdy(p)));
	float medium = veined_noise(p + veined_noise(p * 0.41) * 1.63);
	float micro = veined_noise(p * 3.1 + vec3(1.7, 7.1, 2.0));
	micro = mix(micro, 0.50, smoothstep(0.053, 0.29, footprint));
	float cleavage = smoothstep(0.05, 0.16, abs(medium - 0.48));
	float tint = (0.93 + 0.18 * medium + 0.18 * (micro - 0.5)) * (0.94 + 0.06 * cleavage);
	ALBEDO = pow(max(pigment, vec3(0.001)), vec3(1.43)) * tint;
	ROUGHNESS = 0.91 - 0.19 * medium;
	SPECULAR = 0.27 + micro * 0.09;
}
