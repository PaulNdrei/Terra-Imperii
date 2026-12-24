shader_type spatial;
render_mode unshaded, blend_add, depth_draw_never, cull_disabled, shadows_disabled, fog_disabled;

// A small green light that comes and goes over the grass.
#include "res://Land/common.gdshaderinc"

uniform float strength;

varying float power;

void vertex() {
	vec4 any = INSTANCE_CUSTOM;
	float time = TIME * 0.28 + any.r * 100.0;
	vec3 middle = MODEL_MATRIX[3].xyz + vec3(sin(time * 1.3) + sin(time * 0.7), 0.7 + 0.5 * sin(time * 1.7) + any.g * 1.4, cos(time) + sin(time * 0.6 + 2.0)) * vec3(1.6, 1.0, 1.6);
	power = smoothstep(0.1, 0.9, sin(TIME * (0.8 + any.b * 0.7) + any.r * 60.0)) * step(any.a, strength);
	float far = distance(middle, CAMERA_POSITION_WORLD);
	float size = max(0.24, far * 0.004);
	power *= (1.0 - smoothstep(45.0, 120.0, far)) * (1.0 - air_at(middle, CAMERA_POSITION_WORLD).a) * sight_at(middle.xz).x;
	vec4 view = VIEW_MATRIX * vec4(middle, 1.0);
	view.xy += VERTEX.xy * size * step(0.001, power) * 1.6;
	POSITION = PROJECTION_MATRIX * view;
}

void fragment() {
	float away = length(UV - 0.5) * 2.0;
	float soft = pow(max(1.0 - away, 0.0), 2.0);
	ALBEDO = (vec3(0.62, 1.0, 0.22) * soft * 0.9 + vec3(1.0, 1.0, 0.7) * smoothstep(0.32, 0.12, away) * 1.6) * power;
}
