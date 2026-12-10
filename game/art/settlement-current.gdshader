shader_type spatial;
render_mode cull_disabled;

void fragment() {
	// World-anchored current coordinates continue through every plot edge.
	float streak = sin(UV.x * 4.1 - TIME * 2.8 + 0.7 * sin(UV.y * 20.0));
	float ripple = sin(UV.x * 2.7 - TIME * 1.8 + UV.y * 27.0);
	float crest = smoothstep(1.35, 1.88, streak + ripple);
	ALBEDO = mix(vec3(0.04, 0.27, 0.31), vec3(0.23, 0.49, 0.49), crest);
	ROUGHNESS = 0.37;
}
