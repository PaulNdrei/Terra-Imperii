shader_type spatial;
render_mode unshaded, depth_draw_never, cull_disabled, shadows_disabled, fog_disabled;

// Light snow in a box of air around the camera. A flake that leaves one side comes back at the other side.
#include "res://Land/common.gdshaderinc"

uniform float strength;

varying float power;

void vertex() {
	vec3 any = INSTANCE_CUSTOM.rgb;
	vec3 box = vec3(44.0, 26.0, 44.0);
	vec3 ahead = -INV_VIEW_MATRIX[2].xyz;
	vec3 corner = CAMERA_POSITION_WORLD + ahead * 20.0 - box * 0.5;
	vec3 at = any * box + vec3(TIME * 0.7 + sin(TIME * 0.6 + any.y * 40.0) * 0.8, -TIME * (1.0 + any.x * 0.6), cos(TIME * 0.5 + any.z * 40.0) * 0.8);
	at = corner + mod(at - corner, box);
	vec4 view = VIEW_MATRIX * vec4(at, 1.0);
	float far = -view.z;
	power = step(INSTANCE_CUSTOM.a, strength) * smoothstep(1.5, 5.0, far) * (1.0 - smoothstep(28.0, 40.0, far));
	view.xy += VERTEX.xy * max(0.075, far * 0.0035) * step(0.001, power);
	POSITION = PROJECTION_MATRIX * view;
}

void fragment() {
	ALBEDO = mix(vec3(0.95, 0.97, 1.0), vec3(0.42, 0.52, 0.80), night);
	ALPHA = smoothstep(1.0, 0.3, length(UV - 0.5) * 2.0) * power * 0.85;
}
