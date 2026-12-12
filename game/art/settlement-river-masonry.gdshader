shader_type spatial;

#include "res://art/settlement-river-material.gdshaderinc"

uniform vec4 stone_tint : source_color = vec4(0.49, 0.44, 0.43, 1.0);
varying vec3 world_stone;

void vertex() {
	world_stone = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
}

void fragment() {
	vec3 p = world_stone;
	vec2 grain_uv = vec2(p.x + p.z * 0.71, p.y + p.z * 0.36);
	float mineral = corridor_noise(grain_uv * 11.0);
	float stain = corridor_noise(vec2(p.x * 6.8 + p.z * 4.3, p.y * 14.0));
	float water_mark = -0.18 + (stain - 0.5) * 0.040;
	float wet = 1.0 - smoothstep(water_mark - 0.02, water_mark + 0.21, p.y);
	vec3 stone = stone_tint.rgb * (0.91 + 0.17 * mineral);
	vec3 damp = stone * vec3(0.53, 0.64, 0.65);
	ALBEDO = mix(stone, damp, wet * 0.84);
	ROUGHNESS = mix(0.93, 0.73, wet);
	SPECULAR = 0.24;
}
