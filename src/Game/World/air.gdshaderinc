// The sky, the haze and the lamps, for every shader of the world. DayLight and LampLight set these values.
// They use linear light, not painted (sRGB) colors.

global uniform vec3 sky_top;
global uniform vec3 sky_middle;
global uniform vec3 sky_low;
// The color near the sun at the horizon. The alpha is its strength.
global uniform vec4 sky_glow;
global uniform vec3 sun_way;
// The first distance of the haze, the last one, its strength, and the strength of the mist over low ground.
global uniform vec4 haze_reach;
global uniform float lamps_on;
// The light of the lamps on the ground, from above. The alpha says when a place lights up in the evening.
global uniform sampler2D lamp_map : repeat_disable, filter_linear;
// The corner of the area of the picture, and its length.
global uniform vec4 lamp_area;

// The sky with no clouds. The haze and the water use the same colors, so the horizon has no edge.
vec3 sky_color(vec3 way) {
	float rise = max(way.y, 0.0);
	vec3 color = mix(sky_low, sky_middle, smoothstep(0.0, 0.20, rise));
	color = mix(color, sky_top, smoothstep(0.10, 0.75, rise));
	float side = dot(normalize(way.xz + vec2(0.0001)), normalize(sun_way.xz)) * 0.5 + 0.5;
	float band = 1.0 - smoothstep(0.0, 0.34, rise);
	return mix(color, sky_glow.rgb, clamp(pow(side, 3.5) * sky_glow.a * band * band, 0.0, 1.0));
}

// The color of the air in front of a place, and how much it covers. `mist` is for the low ground.
vec4 haze(vec3 place, vec3 eye, float mist) {
	vec3 to = place - eye;
	float far = length(to);
	float amount = pow(smoothstep(haze_reach.x, haze_reach.y, far), 0.75) * haze_reach.z;
	float low = mist * haze_reach.w * smoothstep(8.0, 90.0, far);
	vec3 way = vec3(to.x, max(to.y, 0.0) + far * 0.03, to.z) / far;
	vec3 color = sky_color(way);
	return vec4(mix(color, sky_low * 0.9 + 0.06, low * (1.0 - amount)), 1.0 - (1.0 - amount) * (1.0 - low));
}

vec3 lamp_light(vec2 place) {
	vec4 lamp = texture(lamp_map, (place - lamp_area.xy) / lamp_area.z);
	// It grows slower than the flame itself, so the light of two lamps has no edge between them.
	float on = smoothstep(lamp.a * 0.5, lamp.a * 0.5 + 0.5, lamps_on);
	float flame = 1.0 + 0.05 * sin(TIME * 9.0 + place.x * 0.3) * sin(TIME * 5.3 + place.y * 0.3);
	// The picture keeps the square root, so that weak light has enough steps.
	return lamp.rgb * lamp.rgb * 4.5 * on * flame;
}
