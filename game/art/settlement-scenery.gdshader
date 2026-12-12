shader_type spatial;

varying vec3 palette;
varying vec3 local_position;

void vertex() {
	palette = COLOR.rgb;
	local_position = VERTEX;
}

float speckle(vec2 p) {
	vec2 cell = floor(p);
	vec2 f = smoothstep(0.0, 1.0, fract(p));
	vec4 phase = vec4(dot(cell, vec2(21.7, 37.2))) + vec4(0.0, 21.7, 37.2, 58.9);
	vec4 s = fract(sin(phase) * 4375.85);
	return mix(mix(s.x, s.y, f.x), mix(s.z, s.w, f.x), f.y);
}

void fragment() {
	float kind = UV.x;
	vec3 p = local_position;
	float pixel = max(length(dFdx(p)), length(dFdy(p)));
	float detail = 1.0 - smoothstep(0.030, 0.080, pixel);
	vec2 grain;
	if (kind < 0.5) {
		grain = vec2(p.x + p.z * 0.61, p.y - p.z * 0.43) * vec2(23.0, 28.0);
	} else if (kind < 1.5) {
		grain = vec2(p.x + p.z, p.y) * vec2(52.0, 6.0);
	} else {
		grain = vec2(p.x - p.z * 0.53, p.y + p.z * 0.36 + p.x * 0.19) * vec2(12.0, 32.0);
	}
	float stipple = speckle(grain) - 0.5;
	ALBEDO = palette * (1.0 + detail * stipple * (kind < 0.5 ? 0.14 : 0.21));
	ROUGHNESS = kind < 0.5 ? 0.93 : 0.98;
}
