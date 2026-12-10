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

// Sparse clustered strokes, in world units rather than tile-local islands.
float grass_strokes(vec2 world) {
	vec2 tile = floor(world);
	float chance = terrain_hash(tile + vec2(17.0, 31.0));
	vec2 offset = vec2(terrain_hash(tile + 71.0), terrain_hash(tile + 49.0)) - 0.5;
	vec2 p = fract(world) - 0.5 - offset * 0.34;
	float angle = terrain_hash(tile + vec2(11.0,9.0)) * 6.2831853;
	float c = cos(angle);
	float a = sin(angle);
	p = vec2(p.x*c - p.y*a, p.x*a + p.y*c) * mix(0.92,1.38,chance);
	p.x += offset.y * p.y;
	float center = length((p + vec2(0.0, 0.025)) * vec2(11.8, 4.0));
	float left = length(vec2(p.x + p.y * 0.57 + 0.12, p.y + 0.03) * vec2(13.0, 5.3));
	float right = length(vec2(p.x - p.y * 0.53 - 0.12, p.y) * vec2(13.0, 5.3));
	return (1.0 - smoothstep(0.43, 1.0, min(center,min(left,right)))) * smoothstep(0.51,0.84,chance);
}

void fragment() {
	vec2 p = UV;
	float pixel_width = max(length(dFdx(p)), length(dFdy(p)));
	float broad = terrain_noise(p * vec2(0.24, 0.30)) - 0.5;
	float mottling = terrain_noise(p * 1.15 + 24.0) - 0.5;
	float grit = terrain_noise(p * 7.0 + 91.0) - 0.5;
	float mask_detail = 1.0 - smoothstep(0.029, 0.10, pixel_width);
	vec3 surface = biome_tint * (1.0 + 0.27 * broad + 0.055 * mottling + 0.075 * grit * mask_detail);
	float green = clamp(UV2.x,0.0,1.0);
	vec2 patch = p * 2.55;
	float meadow = terrain_noise(p * vec2(0.72,0.57) + 9.0);
	float tufts = grass_strokes(patch) * smoothstep(0.36,0.68,meadow);
	surface += green * (meadow-0.5) * vec3(0.060,0.052,0.018);
	float flecks = smoothstep(0.19,0.40,grit) * clamp(UV2.y,0.0,1.0);
	surface += mask_detail * (green * tufts * vec3(0.034,0.033,0.012) + flecks * vec3(0.022,0.019,0.012));
	ALBEDO = surface;
	ROUGHNESS = 0.94;
}
