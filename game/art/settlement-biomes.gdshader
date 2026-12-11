shader_type spatial;

varying vec3 biome_tint;
varying vec2 biome_cover;

void vertex() {
	// Tint is the game's own normalized adjacent-biome blend, including the
	// existing ownership tint. UV is the exact world X/Z coordinate.
	biome_tint = COLOR.rgb;
	biome_cover = UV2;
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
	// World-space material weights use the same continuous field as tint.
	// Keep the base grass unchanged. Warm broken litter is separate from
	// the broader, cooler seams of exposed stone; no baked tile edges.
	float woodland = clamp(biome_cover.x, 0.0, 1.0);
	float rock = clamp(biome_cover.y, 0.0, 1.0);
	vec3 ground = surface;
	vec3 shale = surface;
	if (woodland > 0.001) {
		float litter = smoothstep(0.34, 0.66, terrain_noise(oblique * 1.64 + 38.0) + mottling * 0.27);
		float flecks = terrain_noise(oblique * vec2(6.7, 11.8) + 58.0) - 0.45;
		ground = surface * mix(vec3(0.87, 0.98, 0.83), vec3(1.16, 0.77, 0.57), litter);
		ground *= 0.96 + flecks * 0.15 * mask_detail;
	}
	if (rock > 0.001) {
		vec2 strata_uv = oblique * vec2(1.55, 3.5) + vec2(mottling * 1.8, broad * 1.6);
		float strata = terrain_noise(strata_uv + 73.0);
		float shelf = smoothstep(0.27, 0.73, strata);
		float fracture = 1.0 - smoothstep(0.025, 0.10, abs(strata - 0.43));
		float fine = 1.0 - smoothstep(0.045, 0.20, pixel_width);
		shale = surface * mix(vec3(0.82, 0.88, 0.94), vec3(1.12, 1.10, 1.13), shelf);
		shale *= 1.0 - fracture * 0.17 * fine;
	}
	ALBEDO = surface * max(0.0, 1.0 - woodland - rock) + ground * woodland + shale * rock;
	ROUGHNESS = 0.94 + 0.02 * woodland - 0.11 * rock;
}
