shader_type spatial;
render_mode unshaded, blend_mix, cull_disabled, shadows_disabled, depth_draw_never;

#include "res://Land/common.gdshaderinc"

// The border of a city on the ground: a thin line with a soft light on the inner side. NORMAL points into the land of
// the city. UV.x is 0 on the line and 1 at the inner end.
instance uniform vec4 tint : source_color = vec4(1.0);
instance uniform float strength = 0.0;
varying float part;
varying vec3 place;

void vertex() {
	place = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
	float far = distance(place, CAMERA_POSITION_WORLD);
	// From far, the line keeps some pixels.
	float wide = max(2.6, far * 0.028);
	VERTEX += NORMAL * wide * (UV.x - 0.12);
	VERTEX.y += 0.12 + far * 0.004;
	part = UV.x;
	place = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
}

void fragment() {
	float line = smoothstep(0.0, 0.05, part) * (1.0 - smoothstep(0.13, 0.20, part));
	float inside = (1.0 - smoothstep(0.12, 1.0, part)) * step(0.1, part);
	ALBEDO = tint.rgb;
	ALPHA = clamp((line + inside * 0.38) * strength, 0.0, 1.0);
	FOG = air_at(place, CAMERA_POSITION_WORLD);
}
