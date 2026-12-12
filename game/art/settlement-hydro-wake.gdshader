shader_type spatial;
render_mode cull_disabled, depth_draw_never, shadows_disabled;

uniform float wheel_phase = 0.0;
uniform float reach = 1.0;
uniform vec4 current_water : source_color = vec4(0.221, 0.386, 0.407, 1.0);
uniform vec4 foam_color : source_color = vec4(0.731, 0.808, 0.761, 1.0);

void fragment() {
	// PlaneMesh U follows the river's eastward (+X) current.
	vec2 p = UV;
	float z = abs(p.y - 0.5);
	float edge = smoothstep(0.025, 0.13, p.x) * (1.0 - smoothstep(0.82, 0.975, p.x));
	edge *= 1.0 - smoothstep(0.40, 0.485, z);

	// Narrow intake streaks run into the wheel; a broader wake fans out
	// from the submerged paddles. Both fade into the river's actual surface.
	float stripe = z + 0.042 * sin(p.x * 14.0 - TIME * 3.0 + p.y * 5.2);
	float intake = 1.0 - smoothstep(0.031, 0.088, abs(stripe - 0.29 + p.x * 0.26));
	intake *= 1.0 - smoothstep(0.43, 0.56, p.x);
	float downstream = smoothstep(0.36, 0.52, p.x);
	float fan_width = 0.073 + 0.27 * max(0.0, p.x - 0.40);
	float fan = 1.0 - smoothstep(fan_width, fan_width + 0.14, z);
	float break_up = 0.62 + 0.38 * sin(p.x * 35.0 - TIME * 8.8 + p.y * 24.0);
	float tongue = 0.61 + 0.39 * sin(p.x * 25.0 - TIME * 6.9 - z * 19.0);
	float paddle_pulse = 0.78 + 0.22 * cos(wheel_phase * 8.0 - max(0.0, p.x - 0.40) * 22.0);
	float backwash = downstream * fan * tongue * break_up * paddle_pulse;
	float ripple = edge * max(intake * break_up * 0.46, backwash);
	float sheen = edge * (0.10 * intake + 0.17 * downstream * fan);
	float detail = 1.0 - smoothstep(0.025, 0.12, max(fwidth(p.x), fwidth(p.y)));
	vec3 color = mix(current_water.rgb, foam_color.rgb, ripple * (0.44 + detail * 0.27));
	ALBEDO = color;
	EMISSION = color * 0.035;
	ROUGHNESS = 0.39;
	SPECULAR = 0.26;
	ALPHA = clamp((sheen + ripple * 0.51) * reach, 0.0, 0.52);
}
