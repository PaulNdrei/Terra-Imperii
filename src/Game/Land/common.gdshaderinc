// What all the materials of the land share: the pictures, the shadow of the clouds and the soft light.

uniform sampler2D ground_map : repeat_disable, filter_linear;
// Red is the wood before the last change, green is the wood after it, and blue is the ground with no plants.
uniform sampler2D wood_map : repeat_disable, filter_linear;
uniform sampler2D shape_map : repeat_disable, filter_linear;
uniform sampler2D noise_map : repeat_enable, filter_linear_mipmap;
uniform float map_origin;
uniform float map_length;

vec2 map_place(vec2 place) {
	return (place - map_origin) / map_length;
}

// The share of the ground under trees. After a change, it goes slowly to the new value.
uniform float wood_change;

float wood_at(vec3 wood) {
	return mix(wood.r, wood.g, wood_change);
}

vec3 painted(vec3 color) {
	return mix(color / 12.92, pow((color + 0.055) / 1.055, vec3(2.4)), step(0.04045, color));
}

float cloud_light(vec2 place) {
	float cloud = texture(noise_map, place / 940.0 + TIME * vec2(0.0022, 0.0011)).r;
	return mix(1.0, 0.62, smoothstep(0.53, 0.68, cloud));
}

// The light goes around the shape a little, so no side is black. The edge of the shade is soft but clear.
float soft_light(vec3 normal, vec3 light) {
	float side = dot(normal, light);
	return mix(smoothstep(-0.25, 0.95, side), max(side, 0.0), 0.45);
}
