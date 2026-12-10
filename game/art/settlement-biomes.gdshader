shader_type spatial;

uniform sampler2D grassland_albedo : source_color, filter_linear_mipmap, repeat_enable;
uniform bool has_grassland_albedo = false;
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

// A four-metre periodic sample, with the opposite texture phase blended
// at each seam. The atlas can't create an individual tile rim or interrupt
// the surface at a grid or plot boundary. Use unwrapped derivatives for mips.
vec3 wrapped_grass(vec2 world) {
	vec2 q = world * 0.25;
	vec2 a = fract(q);
	vec2 b = fract(q + vec2(0.5));
	vec2 visibility = smoothstep(vec2(0.035),vec2(0.24),min(a,1.0-a));
	vec2 dx = dFdx(q);
	vec2 dy = dFdy(q);
	vec3 aa = textureGrad(grassland_albedo,a,dx,dy).rgb;
	vec3 ba = textureGrad(grassland_albedo,vec2(b.x,a.y),dx,dy).rgb;
	vec3 ab = textureGrad(grassland_albedo,vec2(a.x,b.y),dx,dy).rgb;
	vec3 bb = textureGrad(grassland_albedo,b,dx,dy).rgb;
	return mix(mix(bb,ab,visibility.x),mix(ba,aa,visibility.x),visibility.y);
}

void fragment() {
	vec2 p = UV;
	float pixel_width = max(length(dFdx(p)), length(dFdy(p)));
	float broad = terrain_noise(p * vec2(0.24, 0.30)) - 0.5;
	float mottling = terrain_noise(p * 1.15 + 24.0) - 0.5;
	float grit = terrain_noise(p * 8.5 + 91.0) - 0.5;
	float mask_detail = 1.0 - smoothstep(0.033, 0.12, pixel_width);
	vec3 surface = biome_tint * (1.0 + 0.18 * broad + 0.11 * mottling + 0.11 * grit * mask_detail);
	if (has_grassland_albedo) {
		float coverage = smoothstep(0.12,0.85,UV2.x);
		vec3 ground = wrapped_grass(p) * mix(vec3(0.72,0.81,0.76),vec3(0.96),UV2.y);
		surface = mix(surface,ground,coverage);
	}
	ALBEDO = surface;
	ROUGHNESS = 0.94;
}
