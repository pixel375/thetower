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

// Blended opposite phases keep each repeating field edge-safe.
// The fields are then mixed in world space to avoid a visible repeat.
// Use unwrapped derivatives for mips.
vec3 wrapped_grass(vec2 q) {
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
		vec2 drift = vec2(terrain_noise(p*0.16+11.0), terrain_noise(p*0.17-14.0)) - 0.5;
		vec2 field = p + drift * 1.45;
		vec2 rotated = vec2(0.788*field.x-0.615*field.y,0.615*field.x+0.788*field.y);
		float second_field = mix(0.39,0.64,terrain_noise(p*0.21+27.0));
		vec3 ground = mix(wrapped_grass(field*0.33),wrapped_grass(rotated*0.23+vec2(0.19,0.23)),second_field);
		float lightness = dot(ground,vec3(0.2126,0.7152,0.0722));
		ground = mix(ground,lightness*vec3(0.82,1.04,0.66),0.38);
		ground *= mix(vec3(0.71,0.79,0.76),vec3(0.92,0.97,0.92),UV2.y);
		surface = mix(surface,ground,coverage);
	}
	ALBEDO = surface;
	ROUGHNESS = 0.94;
}
