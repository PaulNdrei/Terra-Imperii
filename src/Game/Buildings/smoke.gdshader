shader_type spatial;
render_mode unshaded, depth_draw_never, cull_disabled, shadows_disabled, fog_disabled;

// A puff of smoke that rises, grows and goes away. INSTANCE_CUSTOM holds its part of the way and a number of the home.
#include "res://World/air.gdshaderinc"

global uniform float night;

varying float power;
varying float turn;

void vertex() {
	float age = fract(TIME * 0.085 + INSTANCE_CUSTOM.r + INSTANCE_CUSTOM.g);
	float any = INSTANCE_CUSTOM.r * 40.0 + INSTANCE_CUSTOM.g * 90.0;
	turn = any + age * 1.5;
	vec3 at = MODEL_MATRIX[3].xyz;
	at.y += age * 6.5;
	at.x += age * age * 3.4 + sin(any + age * 5.0) * 0.28 * age;
	at.z += age * age * 1.3 + cos(any * 1.7 + age * 4.0) * 0.28 * age;
	float far = distance(at, CAMERA_POSITION_WORLD);
	float size = mix(0.55, 2.7, sqrt(age));
	power = smoothstep(0.0, 0.10, age) * pow(1.0 - age, 1.4) * 1.0 * (1.0 - air_at(at, CAMERA_POSITION_WORLD).a) * smoothstep(9.0, 16.0, far) * smoothstep(0.0, 0.3, sight_at(MODEL_MATRIX[3].xz).x);
	vec4 view = VIEW_MATRIX * vec4(at, 1.0);
	view.xy += VERTEX.xy * size;
	POSITION = PROJECTION_MATRIX * view;
}

void fragment() {
	vec2 at = (UV - 0.5) * 2.0;
	float c = cos(turn);
	float s = sin(turn);
	at = vec2(at.x * c - at.y * s, at.x * s + at.y * c);
	// Three soft balls make one puff, so its border is not a circle.
	float body = max(1.0 - length(at), 0.0) + max(0.62 - length(at - vec2(0.32, 0.12)), 0.0) + max(0.55 - length(at + vec2(0.28, 0.22)), 0.0);
	ALBEDO = mix(vec3(0.80, 0.79, 0.80), vec3(0.42, 0.47, 0.62), night);
	ALPHA = smoothstep(0.0, 0.85, body) * power * step(length(at), 1.0);
}
