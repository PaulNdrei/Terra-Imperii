shader_type spatial;
render_mode unshaded, blend_mix, cull_disabled, shadows_disabled, depth_draw_never, fog_disabled;

#include "res://World/air.gdshaderinc"

// The ground that a new building, field or road will take. The alpha of a point says how far it is inside.
uniform vec4 tint : source_color = vec4(0.6, 0.9, 0.4, 1.0);
uniform float weight = 1.0;
// The marks of the land itself, such as stone, stand only on known land. Else they would tell what the empty map hides.
uniform bool is_of_land = false;
varying vec3 place;

void vertex() {
	place = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
}

void fragment() {
	float edge = smoothstep(0.50, 0.53, COLOR.a);
	float border = edge * (1.0 - smoothstep(0.58, 0.70, COLOR.a));
	float lines = smoothstep(0.42, 0.5, abs(fract((place.x + place.z) / 1.4 - TIME * 0.12) - 0.5));
	ALBEDO = tint.rgb;
	ALPHA = min(1.0, (edge * (0.26 + lines * 0.12) + border * 0.5) * weight) * (is_of_land ? drawn(place.xz) : 1.0);
}
