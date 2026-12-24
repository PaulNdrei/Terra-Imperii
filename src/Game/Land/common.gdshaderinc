// What all the materials of the land share: the pictures, the shadow of the clouds and the soft light.

#include "res://World/air.gdshaderinc"
#include "res://World/seasons.gdshaderinc"

global uniform float night;

uniform sampler2D ground_map : repeat_disable, filter_linear;
// Red is the wood before the last change, green is the wood after it, and blue is the ground with no plants.
// Alpha is the foam at the stones of the river.
uniform sampler2D wood_map : repeat_disable, filter_linear;
uniform sampler2D noise_map : repeat_enable, filter_linear_mipmap;

// The share of the ground under trees. After a change, it goes slowly to the new value.
uniform float wood_change;

float wood_at(vec3 wood) {
	return mix(wood.r, wood.g, wood_change);
}

// Where people wore the grass away: 0 is fresh grass, and 1 is bare earth. Red is the wear before the last change, and
// green the one after it. See `Land/TrailView.cs`.
global uniform sampler2D worn_map : repeat_disable, filter_linear;
global uniform float worn_change;
global uniform float worn_length;

float worn_at(vec2 place) {
	vec2 worn = textureLod(worn_map, place / worn_length, 0.0).rg;
	return mix(worn.r, worn.g, worn_change);
}

// The size of a small plant or stone: many feet take it away.
float untrodden(vec2 root) {
	return 1.0 - smoothstep(0.22, 0.50, worn_at(root));
}

vec3 painted(vec3 color) {
	return mix(color / 12.92, pow((color + 0.055) / 1.055, vec3(2.4)), step(0.04045, color));
}

// At night a person sees less color, and more blue. The light of a lamp shows the true color.
vec3 seen(vec3 color) {
	return mix(color, dot(color, vec3(0.30, 0.55, 0.15)) * vec3(0.56, 0.70, 0.86), night * 0.55);
}

float cloud_light(vec2 place) {
	float cloud = texture(noise_map, place / 940.0 + cloud_drift * vec2(0.0022, 0.0011)).r;
	return mix(1.0, 0.62, smoothstep(0.53, 0.68, cloud));
}

// The light of the lamps on a thing over the ground: a wall, a roof or a person. The picture of the lamps is from
// above, so a wall takes the light of the ground in front of it. `way` is its direction, and `over` its height.
vec3 lamp_on(vec3 place, vec3 way, float over) {
	return lamp_light(place.xz + way.xz * 1.5) * exp(-max(over, 0.0) * 0.32) * mix(1.0, 0.22, clamp(way.y, 0.0, 1.0) * smoothstep(1.2, 2.6, over));
}

// The light goes around the shape a little, so no side is black. The edge of the shade is soft but clear.
float soft_light(vec3 normal, vec3 light) {
	float side = dot(normal, light);
	return mix(smoothstep(-0.25, 0.95, side), max(side, 0.0), 0.45);
}

// The grass is fresh in spring and drier in summer.
float season_green() {
	return spring() * 0.05 - summer() * 0.13 - autumn() * 0.10 - winter() * 0.05;
}

// In autumn the grass goes to gold and rust. In winter it is pale and grey.
vec3 season_grass(vec3 color, float any) {
	vec3 rust = mix(vec3(0.76, 0.58, 0.26), vec3(0.68, 0.43, 0.21), smoothstep(0.42, 0.62, any));
	color = mix(color, rust, autumn() * 0.52);
	return mix(color, mix(vec3(dot(color, vec3(0.35, 0.5, 0.15))), vec3(0.62, 0.58, 0.44), 0.5), winter() * 0.75);
}
