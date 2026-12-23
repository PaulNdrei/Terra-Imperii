shader_type spatial;
render_mode unshaded, cull_disabled, shadows_disabled;

// The warm light in the hole of a window. By day the shape is empty, so the room behind the window shows.
#include "res://World/air.gdshaderinc"

varying vec3 light;
varying float turn;
varying vec3 place;

void vertex() {
	turn = INSTANCE_CUSTOM.r;
	float on = smoothstep(turn - 0.08, turn + 0.04, lamps_on * 1.12 - 0.08);
	float time = TIME * 0.7 + turn * 60.0;
	light = COLOR.rgb * COLOR.a * (1.0 + INSTANCE_CUSTOM.g * sin(time * 5.0) * sin(time * 3.1)) * on;
	VERTEX *= step(0.02, on);
	place = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
}

void fragment() {
	// A lamp stands somewhere behind the window, so one part is brighter.
	vec2 lamp = vec2(0.3 + 0.4 * fract(turn * 7.0), 0.62);
	float near = 1.0 - smoothstep(0.0, 0.95, length((UV - lamp) * vec2(1.0, 0.9)));
	ALBEDO = light * mix(vec3(1.1, 0.75, 0.5), vec3(3.4, 3.4, 3.6), near * near);
	FOG = air_at(place, CAMERA_POSITION_WORLD);
}
