shader_type spatial;
render_mode unshaded, cull_disabled, depth_draw_never, shadows_disabled;

void fragment() {
	// Exposed earth close to the footing. The edge returns to the underlying
	// grass before the grid line, with no projected or baked shadow.
	vec2 corner = max(abs(UV - vec2(0.5)) * 2.0 - vec2(0.35), vec2(0.0));
	float edge = length(corner);
	ALBEDO = vec3(0.38, 0.34, 0.25);
	ALPHA = 0.23 * (1.0 - smoothstep(0.21, 0.65, edge));
}
