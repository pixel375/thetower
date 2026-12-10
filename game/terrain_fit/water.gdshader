shader_type spatial;
render_mode cull_disabled;

void fragment() {
	// UV.y is the cumulative route distance, not a per-piece local offset.
	float a = sin(UV.y * 5.3 - TIME * 4.1 + sin(UV.x * 24.0) * 0.8);
	float b = sin(UV.y * 3.1 - TIME * 2.6 - UV.x * 44.0);
	float glint = smoothstep(1.35, 1.86, a + b);
	ALBEDO = mix(vec3(0.035, 0.30, 0.36), vec3(0.30, 0.63, 0.67), glint);
	ROUGHNESS = 0.33;
}
