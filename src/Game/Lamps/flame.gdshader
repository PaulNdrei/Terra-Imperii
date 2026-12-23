shader_type spatial;
render_mode unshaded, blend_add, depth_draw_never, cull_disabled, shadows_disabled, fog_disabled;

// The flame of a lamp and the glow around it, on a square that always looks at the camera.
#include "res://World/air.gdshaderinc"

varying vec4 glow;
varying vec2 at;
varying float flame;
varying float beat;

void vertex() {
	vec3 middle = MODEL_MATRIX[3].xyz;
	float turn = INSTANCE_CUSTOM.r;
	float on = smoothstep(turn - 0.08, turn + 0.04, lamps_on * 1.12 - 0.08);
	float time = TIME + turn * 60.0;
	beat = 1.0 + INSTANCE_CUSTOM.g * (0.16 * sin(time * 11.0) * sin(time * 6.3) + 0.08 * sin(time * 23.0));
	flame = step(0.5, INSTANCE_CUSTOM.b);
	float far = distance(middle, CAMERA_POSITION_WORLD);

	// From far, the glow keeps a small size on the screen, so a city shines on the map.
	float size = INSTANCE_CUSTOM.a * mix(0.24, 0.30, flame);
	float shown = max(size, far * 0.011);
	float power = mix(0.30, 0.55, flame) * COLOR.a * (size / shown) * (1.0 + smoothstep(200.0, 700.0, far));
	glow = vec4(COLOR.rgb * power * on * beat * (1.0 - haze(middle, CAMERA_POSITION_WORLD, 0.0).a), length(MODEL_MATRIX[1].xyz) / shown);
	at = VERTEX.xy * 2.0;
	vec3 view = (VIEW_MATRIX * vec4(middle, 1.0)).xyz;
	// It is a little nearer to the camera, so that a wall does not cut it.
	view += normalize(-view) * min(0.7, far * 0.2) + vec3(VERTEX.xy * shown * step(0.001, on), 0.0);
	POSITION = PROJECTION_MATRIX * vec4(view, 1.0);
}

void fragment() {
	float away = length(at);
	float soft = pow(max(1.0 - away, 0.0), 2.6);
	vec3 color = glow.rgb * soft;

	// The flame itself: a drop that leans with the wind.
	vec2 drop = at / (glow.a * 1.6);
	drop.x += sin(TIME * 7.0 + beat * 20.0) * 0.12 * max(drop.y, 0.0);
	drop.y = drop.y * 0.62 + 0.12;
	drop.x *= 1.15 + 1.9 * max(drop.y, 0.0);
	float body = smoothstep(1.0, 0.35, length(drop)) * flame;
	color += (glow.rgb * 5.0 + glow.rrr * vec3(1.6, 1.0, 0.45)) * body;
	ALBEDO = color;
}
