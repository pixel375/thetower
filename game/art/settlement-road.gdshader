shader_type spatial;

uniform sampler2D dirt_path_albedo : source_color, filter_linear_mipmap_anisotropic, repeat_disable;
uniform bool has_dirt_path_albedo = false;
uniform sampler2D paved_road_albedo : source_color, filter_linear_mipmap_anisotropic, repeat_disable;
uniform bool preview_paved_surface = false;

varying vec2 ground_position;
varying vec3 clay_tint;

void vertex() {
	ground_position = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xz;
	clay_tint = COLOR.rgb;
}

float soil_hash(vec2 p) {
	return fract(sin(dot(p, vec2(127.1, 311.7))) * 43758.5453);
}

float soil_noise(vec2 p) {
	vec2 i = floor(p);
	vec2 f = fract(p);
	vec2 u = f * f * (3.0 - 2.0 * f);
	return mix(mix(soil_hash(i), soil_hash(i + vec2(1.0, 0.0)), u.x),
		mix(soil_hash(i + vec2(0.0, 1.0)), soil_hash(i + vec2(1.0, 1.0)), u.x), u.y);
}

vec3 packed_earth(vec2 world_position) {
	// One texture repeat per 3 by 3 settlement cells, independent of node
	// transforms or joins between the sixteen one-cell road mesh shapes.
	vec2 uv = world_position / 3.0;
	vec2 dx = dFdx(uv);
	vec2 dy = dFdy(uv);
	vec2 base = fract(uv);
	vec2 offset = fract(uv + vec2(0.5));
	// Fade each unshifted axis out near its wrapping edge, where the
	// half-period alternative is interior. All four combinations are
	// blended near corners. Explicit gradients ignore the wrap reset.
	vec2 edge = min(base, 1.0 - base);
	vec2 weight = smoothstep(vec2(0.0), vec2(0.16), edge);
	vec3 a;
	vec3 b;
	vec3 c;
	vec3 d;
	if (preview_paved_surface) {
		a = textureGrad(paved_road_albedo, base, dx, dy).rgb;
		b = textureGrad(paved_road_albedo, vec2(offset.x, base.y), dx, dy).rgb;
		c = textureGrad(paved_road_albedo, vec2(base.x, offset.y), dx, dy).rgb;
		d = textureGrad(paved_road_albedo, offset, dx, dy).rgb;
	} else {
		a = textureGrad(dirt_path_albedo, base, dx, dy).rgb;
		b = textureGrad(dirt_path_albedo, vec2(offset.x, base.y), dx, dy).rgb;
		c = textureGrad(dirt_path_albedo, vec2(base.x, offset.y), dx, dy).rgb;
		d = textureGrad(dirt_path_albedo, offset, dx, dy).rgb;
	}
	return mix(mix(d, c, weight.x), mix(b, a, weight.x), weight.y);
}

void fragment() {
	if (preview_paved_surface) {
		float shoulder = smoothstep(0.50, 0.63, clay_tint.r);
		float aggregate = soil_noise(ground_position * 5.4);
		vec3 asphalt = packed_earth(ground_position) * vec3(0.95,0.96,0.98);
		vec3 edge = mix(vec3(0.27,0.245,0.21),vec3(0.33,0.31,0.26),aggregate);
		ALBEDO = mix(edge,asphalt,0.35+0.65*shoulder);
	} else if (has_dirt_path_albedo) {
		// Retain readable center/shoulder modulation without recoloring
		// the authored earth with the old placeholder.
		float shoulder = smoothstep(0.50, 0.63, clay_tint.r);
		vec3 earth = packed_earth(ground_position);
		float lightness = dot(earth,vec3(0.2126,0.7152,0.0722));
		earth = mix(earth,lightness*vec3(1.08,0.91,0.73),0.30);
		float edge_variation = mix(0.87,0.96,soil_noise(ground_position*3.7));
		ALBEDO = earth * vec3(0.86,0.90,0.94) * mix(edge_variation,1.0,shoulder);
	} else {
		// Broad packed-earth patches read from play distance. Close-up grit
		// fades with pixel footprint instead of flickering during camera zoom.
		vec2 ground = ground_position;
		float pixel = max(length(dFdx(ground)), length(dFdy(ground)));
		float patches = soil_noise(ground * 2.1) - 0.5;
		float grit = (soil_noise(ground * 19.0) - 0.5) * (1.0 - smoothstep(0.022, 0.062, pixel));
		float stones = smoothstep(0.70, 0.89, soil_noise(ground * 6.0));
		vec3 albedo = clay_tint * (1.0 + patches * 0.16 + grit * 0.075);
		ALBEDO = mix(albedo, vec3(0.49, 0.43, 0.32), stones * 0.15);
	}
	ROUGHNESS = 0.94;
}
