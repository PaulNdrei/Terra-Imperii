shader_type spatial;
render_mode unshaded, depth_draw_never, cull_disabled, shadows_disabled, fog_disabled;

// A cloud of dust from the ground, or of snow in winter. INSTANCE_CUSTOM holds its power, its turn and its size in metres.
#include "res://World/air.gdshaderinc"
#include "res://World/seasons.gdshaderinc"

global uniform float night;

varying float power;
varying float turn;

void vertex() {
	vec3 at = MODEL_MATRIX[3].xyz;
	turn = INSTANCE_CUSTOM.g;
	// Not in the eyes of the person who stands in it.
	power = INSTANCE_CUSTOM.r * (1.0 - air_at(at, CAMERA_POSITION_WORLD).a) * smoothstep(1.0, 4.0, distance(at, CAMERA_POSITION_WORLD));
	vec4 view = VIEW_MATRIX * vec4(at, 1.0);
	view.xy += VERTEX.xy * INSTANCE_CUSTOM.b;
	// Nearer to the eye, so the ground does not cut it with a hard line.
	view.xyz *= 1.0 - 0.45 * INSTANCE_CUSTOM.b / max(-view.z, INSTANCE_CUSTOM.b);
	POSITION = PROJECTION_MATRIX * view;
}

void fragment() {
	vec2 at = (UV - 0.5) * 2.0;
	float c = cos(turn);
	float s = sin(turn);
	at = vec2(at.x * c - at.y * s, at.x * s + at.y * c);
	float body = max(1.0 - length(at), 0.0) + max(0.62 - length(at - vec2(0.32, 0.12)), 0.0) + max(0.55 - length(at + vec2(0.28, 0.22)), 0.0);
	vec3 day = mix(vec3(0.88, 0.68, 0.38), vec3(0.93, 0.95, 0.98), winter());
	ALBEDO = mix(day, day * vec3(0.32, 0.36, 0.50), night);
	ALPHA = smoothstep(0.0, 1.5, body) * power * (1.0 - smoothstep(0.55, 1.0, length(at)));
}
