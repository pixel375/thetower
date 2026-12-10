shader_type spatial;

uniform sampler2D riverbank_albedo : source_color, filter_linear_mipmap_anisotropic, repeat_enable;
uniform float water_level = -0.18;

varying vec3 world_point;
varying vec3 slope_color;

void vertex() {
	world_point = (MODEL_MATRIX * vec4(VERTEX,1.0)).xyz;
	slope_color = COLOR.rgb;
}

// Shared world coordinates span the dry lip, each bend and the neighboring
// plot. Rotated/cropped render chunks never reset the material at their seam.
vec3 bank_surface(vec2 p) {
	vec2 q = p * 0.37;
	vec2 a = fract(q);
	vec2 b = fract(q + vec2(0.5));
	vec2 w = smoothstep(vec2(0.04),vec2(0.24),min(a,1.0-a));
	vec2 dx = dFdx(q);
	vec2 dy = dFdy(q);
	vec3 aa = textureGrad(riverbank_albedo,a,dx,dy).rgb;
	vec3 ba = textureGrad(riverbank_albedo,vec2(b.x,a.y),dx,dy).rgb;
	vec3 ab = textureGrad(riverbank_albedo,vec2(a.x,b.y),dx,dy).rgb;
	vec3 bb = textureGrad(riverbank_albedo,b,dx,dy).rgb;
	return mix(mix(bb,ab,w.x),mix(ba,aa,w.x),w.y);
}

void fragment() {
	float damp = 1.0 - smoothstep(water_level - 0.035,water_level + 0.105,world_point.y);
	vec3 base = mix(bank_surface(world_point.xz),slope_color,0.27);
	ALBEDO = base * mix(vec3(1.0),vec3(0.65,0.69,0.67),damp);
	ROUGHNESS = mix(0.92,0.78,damp);
}
