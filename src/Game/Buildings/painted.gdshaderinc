// What all painted models share: houses, goods, tools and people. The colors are in the points of the mesh.

#include "res://Land/common.gdshaderinc"

// The part of the pixels that shows, for a soft fade with no see-through sorting.
instance uniform float shown : hint_range(0.0, 1.0) = 1.0;
// A warm light for the thing below the pointer.
instance uniform float glow : hint_range(0.0, 1.0) = 0.0;

varying float cloud;
varying vec3 place;
varying float over;

float grain(vec2 pixel) {
	// Interleaved gradient noise: a fine pattern with no visible rows.
	return fract(52.9829189 * fract(dot(floor(pixel), vec2(0.06711056, 0.00583715))));
}

bool is_hidden(vec2 pixel) {
	return grain(pixel) >= shown;
}

vec3 warmed(vec3 color, float facing) {
	return color * (1.0 + glow * 0.16) + vec3(1.0, 0.72, 0.36) * glow * (0.03 + 0.22 * pow(1.0 - facing, 3.0));
}

// Snow on a roof. Below the roof, no snow lies on a floor or a table. `way` is the direction of the surface.
vec3 snowed(vec3 color, vec3 way) {
	float any = texture(noise_map, place.xz / 31.0).r * 0.75 + texture(noise_map, place.xz / 7.0).g * 0.25;
	return mix(color, SNOW, snow(1.0, place.y, any) * smoothstep(0.35, 0.65, way.y) * smoothstep(1.7, 2.5, over) * 0.9);
}
