shader_type spatial;
render_mode cull_disabled;

#include "res://art/settlement-river-material.gdshaderinc"

uniform float north_bank = -18.0;
uniform float south_bank = -14.0;
uniform bool bent_layout = false;
uniform vec4 deep_water : source_color = vec4(0.095, 0.244, 0.282, 1.0);
uniform vec4 current_water : source_color = vec4(0.221, 0.386, 0.407, 1.0);
uniform vec4 river_shallows : source_color = vec4(0.357, 0.431, 0.331, 1.0);
uniform vec4 foam_color : source_color = vec4(0.731, 0.808, 0.761, 1.0);

varying float travel_distance;

void vertex() {
	travel_distance = CUSTOM0.x;
}

float bank_profile(float x, float phase) {
	return 0.29 + 0.065 * sin(x * 1.4 + phase) + 0.032 * sin(x * 3.61 - phase);
}

void fragment() {
	vec2 bed = UV;
	float along = bent_layout ? travel_distance : bed.x;
	float across_stream = bent_layout ? UV2.y : bed.y - (north_bank + south_bank) * 0.5;
	float bank_distance;
	float width;
	if (bent_layout) {
		bank_distance = max(0.0, UV2.x);
		width = max(0.1, (south_bank - north_bank) * 0.5 - 0.23657491);
	} else {
		bank_distance = max(0.0, min(bed.y - north_bank - bank_profile(bed.x, 0.54),
			south_bank - bed.y - bank_profile(bed.x, 2.13)));
		width = max(0.1, (south_bank - north_bank) * 0.5 - 0.29);
	}
	float inner = max(0.0, width - abs(across_stream));
	float from_bank = bent_layout ? mix(bank_distance, max(bank_distance, inner),
		smoothstep(0.19, 0.31, bank_distance)) : bank_distance;
	float core = smoothstep(0.42, 0.97, from_bank / width);
	float shallows = 1.0 - smoothstep(0.05, 0.56, from_bank);
	float resolved = 1.0 - smoothstep(0.035, 0.15, max(fwidth(bed.x), fwidth(bed.y)));

	// Travel distance and relative stream-center coordinates turn the
	// painted streaks with the bend, at a slower pace beside the bank.
	vec2 swift = vec2(along - TIME * 1.16, across_stream);
	vec2 slow = vec2(along - TIME * 0.43, across_stream);
	float streak = corridor_noise(swift * vec2(0.62, 4.25));
	float ribbon = corridor_noise(swift * vec2(1.08, 10.7) + vec2(2.4, 1.0 + 0.48 * streak));
	float sheen = smoothstep(0.37, 0.81, streak) * (0.55 + ribbon * 0.45);
	float quiet = corridor_noise(slow * vec2(1.3, 3.5));
	vec3 channel = deep_water.rgb * (1.08 - 0.16 * core);
	vec3 color = mix(channel, current_water.rgb, 0.05 + sheen * (0.30 + 0.08 * core));
	vec3 edge = river_shallows.rgb * (0.89 + 0.19 * quiet);
	color = mix(color, edge, shallows * 0.87);

	// Thin broken foam at the waterline. This remains a small accent
	// inside the lighter shelf and doesn't outline the channel.
	float fringe = 1.0 - smoothstep(0.020, 0.115 + fwidth(bank_distance), bank_distance);
	float foam = fringe * smoothstep(0.54, 0.82, quiet) * (0.13 + 0.23 * resolved);
	float flecks = smoothstep(0.73, 0.94, ribbon) * smoothstep(0.55, 0.78, streak) * resolved;
	color = mix(color, foam_color.rgb, foam + flecks * 0.14 * (1.0 - shallows));

	ALBEDO = color;
	ROUGHNESS = mix(0.37, 0.67, shallows) - sheen * 0.06;
	SPECULAR = 0.23;
	EMISSION = color * 0.035;
}
