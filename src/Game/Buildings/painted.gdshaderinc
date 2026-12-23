// What all painted models share: houses, goods, tools and people. The colors are in the points of the mesh.

#include "res://Land/common.gdshaderinc"

// The part of the pixels that shows, for a soft fade with no see-through sorting.
instance uniform float shown : hint_range(0.0, 1.0) = 1.0;
// A warm light for the thing below the pointer.
instance uniform float glow : hint_range(0.0, 1.0) = 0.0;

varying float cloud;

bool is_hidden(vec2 pixel) {
	// Interleaved gradient noise: a fine pattern with no visible rows.
	return fract(52.9829189 * fract(dot(floor(pixel), vec2(0.06711056, 0.00583715)))) >= shown;
}

vec3 warmed(vec3 color, float facing) {
	return color * (1.0 + glow * 0.16) + vec3(1.0, 0.72, 0.36) * glow * (0.03 + 0.22 * pow(1.0 - facing, 3.0));
}
