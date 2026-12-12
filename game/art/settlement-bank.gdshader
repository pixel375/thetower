shader_type spatial;

#include "res://art/settlement-river-material.gdshaderinc"

varying vec3 bank_position;
varying vec3 bank_tint;

void vertex() {
	bank_position = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
	bank_tint = COLOR.rgb;
	// The dry margin and bank start at the same plane. Ease the lighting
	// onto the existing slope so the first row doesn't draw a hard outline.
	float slope = smoothstep(0.0, 0.082, -0.030 - bank_position.y);
	NORMAL = normalize(mix(vec3(0.0, 1.0, 0.0), NORMAL, slope));
}

void fragment() {
	vec2 p = bank_position.xz;
	float clods = corridor_noise(p * vec2(2.1, 2.8));
	vec3 silt = corridor_silt(p, clods);
	float depth = clamp(-0.030 - bank_position.y, 0.0, 0.24);
	float damp = smoothstep(0.018, 0.15, depth + (clods - 0.5) * 0.04);
	vec3 wet_earth = mix(silt, bank_tint * vec3(0.64, 0.66, 0.65), 0.51);
	ALBEDO = mix(silt, wet_earth, damp);
	ROUGHNESS = mix(0.94, 0.81, damp);
	SPECULAR = 0.25;
}
