// World-space pigment keeps the flat ground and the sloped bank in phase.
float corridor_hash(vec2 p) {
	vec3 q = fract(vec3(p.xyx) * vec3(0.1031, 0.1030, 0.0973));
	q += dot(q, q.yzx + 33.33);
	return fract((q.x + q.y) * q.z);
}

float corridor_noise(vec2 p) {
	vec2 cell = floor(p);
	vec2 f = fract(p);
	vec2 t = f * f * (3.0 - 2.0 * f);
	return mix(mix(corridor_hash(cell), corridor_hash(cell + vec2(1.0, 0.0)), t.x),
		mix(corridor_hash(cell + vec2(0.0, 1.0)), corridor_hash(cell + vec2(1.0)), t.x), t.y);
}

vec3 corridor_silt(vec2 p, float mottling) {
	float pores = corridor_noise(p * vec2(5.6, 6.9));
	return vec3(0.425, 0.398, 0.305) * (0.86 + 0.19 * mottling + 0.095 * pores);
}
