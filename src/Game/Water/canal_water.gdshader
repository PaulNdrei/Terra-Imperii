shader_type spatial;
render_mode depth_draw_never, cull_back;

#include "res://Land/common.gdshaderinc"

uniform sampler2D ripple_map : repeat_enable, filter_linear_mipmap;

// The picture of a button shows a clear summer day at each hour.
uniform bool is_photo = false;

varying vec3 place;

// The colors of the river of the place, so that nobody sees a border at the mouth.
uniform vec3 river_edge = vec3(0.53, 0.63, 0.49);
uniform vec3 river_deep = vec3(0.14, 0.42, 0.39);

void vertex() {
	place = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
}

vec2 moving(vec2 at, vec2 flow) {
	float time = TIME * 0.45;
	vec2 parts = vec2(fract(time), fract(time + 0.5));
	vec2 first = texture(ripple_map, at / 5.0 - flow * parts.x * 0.22).rg;
	vec2 second = texture(ripple_map, at / 5.0 - flow * parts.y * 0.22 + 0.37).rg;
	return mix(first, second, abs(parts.x * 2.0 - 1.0)) - 0.5;
}

void fragment() {
	// Over the river, the water of the river takes its place.
	float river = is_photo ? 0.0 : smoothstep(0.0, 0.05, texture(shape_map, map_place(place.xz)).r);
	vec2 waves = moving(place.xz, UV) * 0.7;
	vec3 color = mix(river_edge, river_deep, 0.72) * (0.94 + 0.12 * texture(noise_map, place.xz / 9.0).g);
	color = mix(color, vec3(dot(color, vec3(0.3, 0.5, 0.2))), winter() * 0.3);
	vec3 body = painted(color);
	vec3 up = vec3(waves.x, 1.0, waves.y);
	NORMAL = normalize((VIEW_MATRIX * vec4(normalize(up), 0.0)).xyz);
	vec3 way = normalize(place - CAMERA_POSITION_WORLD);
	vec3 surface = normalize(up * vec3(0.55, 1.0, 0.55));
	vec3 mirror = reflect(way, surface);
	mirror.y = abs(mirror.y) + 0.08;
	float share = is_photo ? 0.1 : 0.03 + 0.60 * pow(1.0 - clamp(dot(-way, surface), 0.0, 1.0), 4.0);
	ALBEDO = (is_photo ? body : seen(body)) * (1.0 - share);
	EMISSION = is_photo ? vec3(0.0) : sky_color(normalize(mirror)) * share + body * lamp_light(place.xz);
	ALPHA = 0.80 * (1.0 - river);
	ROUGHNESS = 0.16;
	SPECULAR = 0.38;
	FOG = is_photo ? vec4(0.0) : air_at(place, CAMERA_POSITION_WORLD);
}
