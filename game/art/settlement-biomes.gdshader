shader_type spatial;

varying vec3 biome_tint;

void vertex() {
	// Tint is the game's own normalized adjacent-biome blend, including the
	// existing ownership tint. UV is the exact world X/Z coordinate.
	biome_tint = COLOR.rgb;
}

float terrain_hash(vec2 p) {
	vec3 q = fract(vec3(p.xyx) * vec3(0.1031, 0.1030, 0.0973));
	q += dot(q, q.yzx + 33.33);
	return fract((q.x + q.y) * q.z);
}

float terrain_noise(vec2 p) {
	vec2 i = floor(p);
	vec2 f = fract(p);
	vec2 t = f * f * (3.0 - 2.0 * f);
	return mix(mix(terrain_hash(i), terrain_hash(i + vec2(1.0, 0.0)), t.x),
		mix(terrain_hash(i + vec2(0.0, 1.0)), terrain_hash(i + vec2(1.0)), t.x), t.y);
}

void fragment() {
	vec2 p = UV;
	float pixel_width = max(length(dFdx(p)), length(dFdy(p)));
	// Broad ground variation follows world coordinates, not the plot or
	// the build grid. Offset and rotate the middle octave so the pattern
	// doesn't read as another set of squares laid over the grass.
	vec2 oblique = vec2(p.x * 0.80 + p.y * 0.60, p.y * 0.80 - p.x * 0.60);
	float broad = terrain_noise(p * vec2(0.23, 0.28)) - 0.5;
	float mottling = terrain_noise(oblique * 1.02 + 24.0) - 0.5;
	float grit = terrain_noise(oblique * 8.5 + 91.0) - 0.5;
	float mask_detail = 1.0 - smoothstep(0.033, 0.12, pixel_width);
	vec3 surface = biome_tint * (1.0 + 0.20 * broad + 0.065 * mottling + 0.085 * grit * mask_detail);
	ALBEDO = surface;
	ROUGHNESS = 0.94;
}
