// How wet the ground is. The picture has the water of the river and the canals: red is before the last change, and green is
// after it. Blue is how well the soil feeds the grain. The rain comes on top. `WetGround.cs` gives these values.

uniform sampler2D wet_map : repeat_disable, filter_linear;
uniform float wet_change = 1.0;
uniform float rain = 1.0;

// The help while the player places a field or a canal, from 0 to 1.
uniform float water_help = 0.0;

float wet_of(vec3 wet) {
	return clamp(mix(wet.r, wet.g, wet_change) + rain, 0.0, 1.0);
}

// Dry grass is pale, with some bare earth.
vec3 thirsty(vec3 color, vec2 place, float any, float known) {
	float dry = (1.0 - wet_of(texture(wet_map, map_place(place)).rgb)) * known;
	vec3 straw = mix(vec3(0.84, 0.75, 0.50), vec3(0.76, 0.63, 0.42), smoothstep(0.42, 0.66, any));
	return mix(color, straw, smoothstep(0.05, 0.85, dry) * 0.72);
}

// Blue ground gives grain, and orange ground is too dry. The difference is also one of light and dark. `open` is 0 where
// nobody can place a field.
vec3 with_water_help(vec3 color, vec2 place, float open) {
	vec3 here = texture(wet_map, map_place(place)).rgb;
	float wet = wet_of(here);
	vec3 sign = mix(vec3(0.93, 0.63, 0.30), vec3(0.12, 0.42, 0.55), smoothstep(0.35, 0.95, wet));
	return mix(color, sign, water_help * 0.55 * smoothstep(0.08, 0.3, here.b * open));
}
