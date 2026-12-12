shader_type spatial;

#include "res://art/settlement-river-material.gdshaderinc"

uniform bool show_river_margin = false;
uniform sampler2D river_stations : filter_nearest, repeat_disable;
uniform int river_minimum_column;
uniform float river_north = -18.0;
uniform float river_width = 4.0;

uniform sampler2D grass_detail : filter_linear_mipmap_anisotropic, repeat_enable;
uniform bool use_grass_detail = false;

varying vec3 biome_tint;
varying vec2 biome_cover;
varying vec2 climate_cover;

void vertex() {
	// Tint is the game's own normalized adjacent-biome blend, including the
	// existing ownership tint. UV is the exact world X/Z coordinate.
	biome_tint = COLOR.rgb;
	biome_cover = UV2;
	climate_cover = CUSTOM0.rg;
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

// Linear triangles join at shared samples. Slate varies in broad planar
// facets without drawing dark rounded outlines across the build grid.
float weathered_slabs(vec2 p) {
	vec2 cell = floor(p);
	vec2 f = fract(p);
	float a = terrain_hash(cell);
	float b = terrain_hash(cell + vec2(1.0, 0.0));
	float c = terrain_hash(cell + vec2(0.0, 1.0));
	float d = terrain_hash(cell + vec2(1.0, 1.0));
	return f.x + f.y <= 1.0 ? a + (b - a) * f.x + (c - a) * f.y :
		d + (c - d) * (1.0 - f.x) + (b - d) * (1.0 - f.y);
}

float distance_to_wet_column(vec2 p, int column) {
	int index = clamp(column - river_minimum_column, 0, textureSize(river_stations, 0).x - 1);
	float north = river_north + texelFetch(river_stations, ivec2(index, 0), 0).r;
	float dx = max(0.0, max(float(column) - p.x, p.x - float(column + 1)));
	float dz = max(0.0, max(north - p.y, p.y - north - river_width));
	return length(vec2(dx, dz));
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
	vec3 surface = biome_tint * (1.0 + 0.15 * broad + 0.050 * mottling + 0.055 * grit * mask_detail);
	// World-space material weights use the same continuous field as tint.
	// Warm litter and exposed shale keep their separate material weights.
	// Grass uses the same continuous field and world coordinates.
	float woodland = clamp(biome_cover.x, 0.0, 1.0);
	float rock = clamp(biome_cover.y, 0.0, 1.0);
	vec3 ground = surface;
	vec3 shale = surface;
	if (woodland > 0.001) {
		float litter = smoothstep(0.34, 0.66, terrain_noise(oblique * 2.14 + 38.0) + mottling * 0.32);
		float flecks = terrain_noise(oblique * vec2(6.7, 11.8) + 58.0) - 0.45;
		ground = surface * mix(vec3(0.92, 0.96, 0.86), vec3(1.05, 0.87, 0.72), litter);
		ground *= 0.98 + flecks * 0.18 * mask_detail;
	}
	if (rock > 0.001) {
		vec2 strata_uv = oblique * vec2(1.28, 2.91) + vec2(mottling * 0.51, broad * 0.64);
		float shelf = smoothstep(0.22, 0.79, weathered_slabs(strata_uv + 73.0));
		float grit_ridge = weathered_slabs(oblique * vec2(6.4, 8.1) + 31.0) - 0.5;
		shale = surface * mix(vec3(0.87, 0.91, 0.95), vec3(1.07, 1.05, 1.09), shelf);
		shale *= 1.0 + grit_ridge * 0.13 * mask_detail;
	}
	vec3 terrain = surface * max(0.0, 1.0 - woodland - rock) + ground * woodland + shale * rock;
	float rough = 0.94 + 0.02 * woodland - 0.11 * rock;

	// Blend from the same continuous material field. Wind-packed frost
	// catches a little more light; dry soil stays matte with fine gravel.
	float frost = clamp(climate_cover.x, 0.0, 1.0);
	float arid = clamp(climate_cover.y, 0.0, 1.0);
	float grass = clamp(1.0 - woodland - rock - frost - arid, 0.0, 1.0);
	if (use_grass_detail && grass > 0.001) {
		// Reference blade shapes survive at play distance. Rotated samples,
		// mipmaps and a distance fade suppress stamp repeats and shimmer.
		float blades = texture(grass_detail, oblique / 2.65).r - 0.5;
		float second = texture(grass_detail, vec2(-p.y, p.x) / 1.83 + 0.37).r - 0.5;
		float tuft = mix(blades, second, 0.30);
		float coverage = grass * (1.0 - smoothstep(0.040, 0.13, pixel_width));
		terrain *= 1.0 + tuft * coverage * vec3(0.50, 0.43, 0.34);
	}
	if (frost > 0.001) {
		vec2 wind = oblique * vec2(1.12, 3.04) + vec2(broad * 0.45, mottling * 0.5);
		float powder = smoothstep(0.26, 0.74, terrain_noise(wind + 14.0));
		float crystal = terrain_noise(wind * 4.8 + 23.0) - 0.45;
		vec3 crust = surface * mix(vec3(0.88, 0.93, 0.97), vec3(1.00, 1.015, 1.035), powder);
		crust *= 1.0 + 0.11 * crystal * mask_detail;
		terrain += frost * (crust - surface);
		rough += frost * mix(-0.11, -0.02, powder);
	}
	if (arid > 0.001) {
		float hardpan = smoothstep(0.25, 0.74, weathered_slabs(oblique * vec2(1.48, 2.37) + 49.0));
		float pebble = smoothstep(0.68, 0.87, weathered_slabs(oblique * vec2(9.7, 12.4) + 16.0));
		vec3 earth = surface * mix(vec3(0.98, 0.90, 0.80), vec3(1.04, 1.00, 0.95), hardpan);
		earth *= 1.0 - 0.12 * pebble * mask_detail;
		terrain += arid * (earth - surface);
		rough += arid * 0.04;
	}

	// Distance to the nearest wet column follows both faces of a turn.
	// Stay on the existing dry ground mesh, under the grid and road nodes.
	if (show_river_margin && p.y > river_north - 1.15 && p.y < river_north + river_width + 2.15) {
		int column = int(floor(p.x));
		float distance = min(distance_to_wet_column(p, column),
			min(distance_to_wet_column(p, column - 1), distance_to_wet_column(p, column + 1)));
		float clods = corridor_noise(p * vec2(2.1, 2.8));
		float reach = 0.58 + 0.33 * clods;
		float damp = 1.0 - smoothstep(0.0, reach, distance);
		terrain = mix(terrain, corridor_silt(p, clods), damp);
		rough = mix(rough, 0.94, damp);
	}

	ALBEDO = terrain;
	ROUGHNESS = clamp(rough, 0.0, 1.0);
}
