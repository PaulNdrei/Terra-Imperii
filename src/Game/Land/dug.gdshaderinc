// The ground of a zone with a material. Red is how much people dug out of it, and green is how rich it was.
// See `Land/DugView.cs`.
uniform sampler2D dug_map : repeat_disable, filter_linear;
uniform float dug_length = 1.0;

const vec3 CUT = vec3(0.86, 0.81, 0.71);
const vec3 PIT = vec3(0.46, 0.40, 0.32);

// Poor rock has more grass on it. Where people dug, fresh pale cuts and dark holes cover it.
vec3 dug_rock(vec3 rock, vec3 grass, vec2 place, float large, float small, float height) {
	vec2 dug = texture(dug_map, (place + 1.0) / dug_length).rg;
	rock = mix(rock, grass, smoothstep(0.42, 0.62, large + small * 0.2 - dug.g * 0.55) * 0.75);
	float broken = smoothstep(0.62, 0.40, large * 0.6 + small * 0.4 + (1.0 - dug.r) * 0.55);
	float hole = smoothstep(0.55, 0.40, small + (1.0 - dug.r) * 0.35) * broken;
	float shelf = 0.94 + 0.06 * sin(height * 9.0 + large * 5.0);
	return mix(mix(rock, CUT * shelf, broken * 0.85), PIT, hole * 0.55);
}
