shader_type spatial;

uniform vec4 tint : source_color;
uniform sampler2D surface_detail : source_color, filter_linear_mipmap, repeat_enable;
uniform bool has_surface_detail = false;
uniform float sampling_scale = 0.25;
varying vec2 ground_position;

void vertex() {
	ground_position = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xz;
}

void fragment() {
	vec2 p = ground_position * sampling_scale;
	float tone = 1.0 + sin(p.x * 1.3 + sin(p.y * 2.1)) * 0.055
		+ cos(p.y * 1.7 - p.x * 0.6) * 0.045;
	if (has_surface_detail) {
		vec3 sample_a = texture(surface_detail, p).rgb;
		vec3 sample_b = texture(surface_detail, vec2(p.y, -p.x) * 1.37 + 0.41).rgb;
		float detail = dot(mix(sample_a, sample_b, 0.35), vec3(0.30, 0.59, 0.11));
		tone *= 0.89 + detail * 0.37;
	}
	ALBEDO = tint.rgb * tone * 0.74;
	ROUGHNESS = 0.92;
}
