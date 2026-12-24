shader_type spatial;
render_mode depth_draw_never, cull_back;

#include "common.gdshaderinc"
#include "fords.gdshaderinc"

uniform sampler2D flow_map : repeat_disable, filter_linear;
uniform sampler2D ripple_map : repeat_enable, filter_linear_mipmap;

varying vec3 place;

const vec3 SHALLOW = vec3(0.38, 0.76, 0.70);
const vec3 TURQUOISE = vec3(0.10, 0.58, 0.63);
const vec3 DEEP = vec3(0.04, 0.27, 0.44);
const vec3 RIVER = vec3(0.17, 0.50, 0.52);
const vec3 FOAM = vec3(0.97, 0.98, 0.94);

void vertex() {
	place = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
}

// The picture of the waves moves with the river. Two copies change place, so that it never stretches.
vec2 river_waves(vec2 at, vec2 flow) {
	float time = TIME * 0.45;
	vec2 parts = vec2(fract(time), fract(time + 0.5));
	vec2 first = texture(ripple_map, at / 6.5 - flow * parts.x * 0.30).rg;
	vec2 second = texture(ripple_map, at / 6.5 - flow * parts.y * 0.30 + 0.37).rg;
	return mix(first, second, abs(parts.x * 2.0 - 1.0)) - 0.5;
}

void fragment() {
	vec2 past = abs(map_place(place.xz) - 0.5);
	float known = 1.0 - smoothstep(0.47, 0.495, max(past.x, past.y));
	vec4 shape = texture(shape_map, map_place(place.xz));
	float depth = mix(12.0, shape.r, known);
	vec4 flow_here = texture(flow_map, map_place(place.xz));
	float river = flow_here.a * known;
	float shore = mix(64.0, flow_here.b * 64.0, known);
	vec2 flow = flow_here.rg * 2.0 - 1.0;
	vec4 noise = texture(noise_map, place.xz / 23.0 + TIME * 0.008);
	vec4 wide = texture(noise_map, place.xz / 240.0);

	vec2 waves = texture(ripple_map, place.xz / 17.0 + TIME * vec2(0.022, 0.012)).rg - 0.5;
	waves += texture(ripple_map, place.xz / 9.0 - TIME * vec2(0.017, 0.028)).rg - 0.5;
	waves += (texture(ripple_map, place.xz / 71.0 + TIME * vec2(0.006, -0.004)).rg - 0.5) * 1.2;
	waves = mix(waves * 0.5, river_waves(place.xz, flow) * 0.9, river);

	float open_sea = smoothstep(4.0, 11.5, depth + (wide.r - 0.5) * 5.0);
	vec3 color = mix(SHALLOW, TURQUOISE, smoothstep(0.1, 2.6, depth + (noise.g - 0.5) * 1.2));
	color = mix(color, DEEP, open_sea);
	color = mix(color, RIVER, river * 0.75);
	color *= 0.96 + 0.10 * smoothstep(0.3, 0.75, noise.r);

	// Lines of foam go to the beach, and break into pieces.
	float line = fract(shore / 7.5 + TIME * 0.11 + (noise.b - 0.5) * 0.9 + wide.g * 2.0);
	float bands = smoothstep(0.80, 0.93, line) * (1.0 - smoothstep(0.96, 1.0, line));
	bands *= (1.0 - smoothstep(5.0, 24.0, shore)) * smoothstep(0.42, 0.56, noise.g + (1.0 - shore / 24.0) * 0.12);
	float swash = 0.15 + 0.11 * sin(TIME * 0.8 + wide.r * 25.0);
	float edge = 1.0 - smoothstep(swash, swash + 0.12, depth + (noise.r - 0.5) * 0.35);
	float foam = max(bands * 0.8, edge * 0.9) * (1.0 - river);
	float bank = 1.0 - smoothstep(0.10, 0.22, depth + (noise.r - 0.5) * 0.35);
	float rapid = (1.0 - smoothstep(0.25, 0.75, depth)) * smoothstep(0.10, 0.2, length(waves) * 0.7);
	foam = max(foam, max(bank * 0.35, rapid * 0.7) * river);
	float ford = ford_at(place.xz);
	foam = ford_foam(foam, ford, waves);

	float far = length(VERTEX);
	vec3 up = vec3(waves.x, 1.0, waves.y) * vec3(0.75, 1.0, 0.75);
	NORMAL = normalize((VIEW_MATRIX * vec4(normalize(up), 0.0)).xyz);
	color = mix(color, vec3(dot(color, vec3(0.3, 0.5, 0.2))), winter() * 0.3);
	vec3 body = painted(mix(color, FOAM, foam));
	float clear = 1.0 - exp(-max(depth, 0.0) * mix(0.85, 1.5, river));
	ALPHA = max(mix(0.42, 0.97, clear), foam) * smoothstep(0.0, 0.05, depth);
	ROUGHNESS = mix(0.13 + 0.12 * smoothstep(100.0, 900.0, far), 0.9, foam);
	SPECULAR = mix(0.38, 0.1, foam);

	// The water shows the sky. It shows more of it at a flat angle.
	vec3 way = normalize(place - CAMERA_POSITION_WORLD);
	vec3 surface = normalize(up * vec3(0.55, 1.0, 0.55));
	vec3 mirror = reflect(way, surface);
	mirror.y = abs(mirror.y) + 0.08;
	float share = (0.03 + 0.72 * pow(1.0 - clamp(dot(-way, surface), 0.0, 1.0), 4.0)) * (1.0 - foam * 0.8);
	ALBEDO = seen(body) * (1.0 - share);
	EMISSION = sky_color(normalize(mirror)) * share + body * lamp_light(place.xz);
	ALPHA = max(ALPHA, share * smoothstep(0.0, 0.05, depth));
	ALPHA = ford_clear(ALPHA, ford, foam, share, depth);
	FOG = haze(place, CAMERA_POSITION_WORLD, mist_at(place, shape * known, 0.0));
}
