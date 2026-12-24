shader_type spatial;
render_mode depth_draw_never, cull_back;

#include "common.gdshaderinc"
#include "fords.gdshaderinc"

global uniform vec3 moon_way;
uniform sampler2D flow_map : repeat_disable, filter_linear;
// The foam at the stones of the river, from `GroundCover`.
uniform sampler2D foam_map : repeat_disable, filter_linear;
uniform sampler2D ripple_map : repeat_enable, filter_linear_mipmap;

// The colors of the place, from `Terra.Play.Maps.WaterLook`.
uniform vec3 river_edge = vec3(0.54, 0.61, 0.45);
uniform vec3 river_deep = vec3(0.20, 0.40, 0.31);
uniform vec3 sea_edge = vec3(0.55, 0.75, 0.68);
uniform vec3 sea_middle = vec3(0.22, 0.54, 0.56);
uniform vec3 sea_deep = vec3(0.09, 0.28, 0.42);
// The lines of the flow and the mirror of the bank. The low quality has none of them.
uniform bool living = true;

varying vec3 place;

const vec3 FOAM = vec3(0.95, 0.97, 0.93);
const vec3 LEAVES = vec3(0.030, 0.050, 0.014);

void vertex() {
	place = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
}

// The picture of the waves moves with the river. Two copies change place, so that it never stretches.
vec2 river_waves(vec2 at, vec2 flow, vec4 step_xy) {
	float time = TIME * 0.32;
	vec2 parts = vec2(fract(time), fract(time + 0.5));
	vec4 steps = step_xy / 5.5;
	vec2 first = textureGrad(ripple_map, at / 5.5 - flow * parts.x * 0.26, steps.xy, steps.zw).rg;
	vec2 second = textureGrad(ripple_map, at / 5.5 - flow * parts.y * 0.26 + 0.37, steps.xy, steps.zw).rg;
	return mix(first, second, abs(parts.x * 2.0 - 1.0)) - 0.5;
}

// Long calm lines on the river. The mean of a noise along the flow is a line, in any bend and in any canal.
float flow_lines(vec2 at, vec2 flow, vec4 step_xy) {
	float time = TIME * 0.16;
	vec2 parts = vec2(fract(time), fract(time + 0.5));
	vec4 steps = step_xy / 8.0;
	vec2 sum = vec2(0.0);
	for (int i = -1; i <= 1; i++) {
		vec2 along = at + flow * float(i) * 1.5;
		sum.x += textureGrad(noise_map, (along - flow * parts.x * 3.6) / 8.0, steps.xy, steps.zw).b;
		sum.y += textureGrad(noise_map, (along - flow * parts.y * 3.6) / 8.0 + 0.43, steps.xy, steps.zw).b;
	}
	return mix(sum.x, sum.y, abs(parts.x * 2.0 - 1.0)) / 3.0;
}

// How much of the bank and its trees stands in front of the sky, along the way of the mirror.
float bank_in_mirror(vec3 from, vec3 way) {
	float flat_length = max(length(way.xz), 0.05);
	vec2 over = way.xz / flat_length;
	float rise = way.y / flat_length;
	float dark = 0.0;
	float reach = 3.0;
	for (int i = 0; i < 3; i++) {
		vec2 at = map_place(from.xz + over * reach);
		vec4 land = textureLod(shape_map, at, 0.0);
		float trees = wood_at(textureLod(wood_map, at, 0.0));
		float top = land.g + smoothstep(0.15, 0.7, trees) * 6.5 + (land.r < 0.0 ? 0.5 : 0.0);
		dark = max(dark, smoothstep(-0.3, 0.9, (top - from.y) - rise * reach) * (1.0 - float(i) * 0.15));
		reach *= 2.3;
	}
	return dark;
}

void fragment() {
	vec2 at = map_place(place.xz);
	vec2 past = abs(at - 0.5);
	float known = 1.0 - smoothstep(0.47, 0.495, max(past.x, past.y));
	vec4 shape = texture(shape_map, at);
	float depth = mix(12.0, shape.r, known);
	vec4 flow_here = texture(flow_map, at);
	float river = flow_here.a * known;
	float shore = mix(64.0, flow_here.b * 64.0, known);
	vec2 flow = flow_here.rg * 2.0 - 1.0;
	vec4 noise = texture(noise_map, place.xz / 23.0);
	vec4 wide = texture(noise_map, place.xz / 240.0);
	float far = length(VERTEX);
	vec4 step_xy = vec4(dFdx(place.xz), dFdy(place.xz));

	// The thin water at the bank goes away in some places, so the line of the bank bends. Never in the middle, because
	// people walk through a ford.
	float beside = 1.0 - smoothstep(1.5, 5.5, shore);
	float bend = ((noise.r - 0.55) * 2.2 + (noise.a - 0.5) * 1.1) * beside * river;
	float level = depth + min(bend, 0.12);
	// The color follows a softer bed, so that a ford has no straight end. The edge of the water follows the true one.
	float seen_level = mix(12.0, shape.a, known) + min(bend, 0.12);

	vec2 waves = vec2(0.0);
	if (river > 0.004) {
		waves = river_waves(place.xz, flow, step_xy) * 0.5 * river;
	}
	if (river < 0.996) {
		vec2 sea = textureGrad(ripple_map, place.xz / 17.0 + TIME * vec2(0.022, 0.012), step_xy.xy / 17.0, step_xy.zw / 17.0).rg - 0.5;
		sea += textureGrad(ripple_map, place.xz / 9.0 - TIME * vec2(0.017, 0.028), step_xy.xy / 9.0, step_xy.zw / 9.0).rg - 0.5;
		sea += (textureGrad(ripple_map, place.xz / 71.0 + TIME * vec2(0.006, -0.004), step_xy.xy / 71.0, step_xy.zw / 71.0).rg - 0.5) * 1.2;
		waves += sea * 0.5 * (1.0 - river);
	}

	float open_sea = smoothstep(3.0, 13.0, depth + (wide.r - 0.5) * 6.0);
	vec3 color = mix(sea_edge, sea_middle, smoothstep(0.1, 3.2, depth + (noise.g - 0.5) * 1.2));
	color = mix(color, sea_deep, open_sea);
	vec3 stream = mix(river_edge, river_deep, smoothstep(0.10, 0.95, seen_level + (noise.g - 0.5) * 0.5 + (wide.g - 0.5) * 0.7));
	color = mix(color, stream, river);
	color *= 0.96 + 0.08 * smoothstep(0.3, 0.75, noise.r);

	// The lines of the flow are only for near and middle views. From far they are thinner than a pixel.
	float lines = 0.5;
	float seen_lines = river * (1.0 - smoothstep(140.0, 420.0, far));
	if (living && seen_lines > 0.004) {
		lines = mix(0.5, flow_lines(place.xz, flow, step_xy), seen_lines);
		color *= 1.0 + clamp((lines - 0.5) * 0.9, -0.10, 0.13);
		waves *= 0.55 + smoothstep(0.40, 0.64, lines) * 0.5;
	}

	// Lines of foam go to the beach, and break into pieces.
	float line = fract(shore / 8.5 + TIME * 0.075 + (noise.b - 0.5) * 0.9 + wide.g * 2.0);
	float bands = smoothstep(0.74, 0.93, line) * (1.0 - smoothstep(0.95, 1.0, line));
	bands *= (1.0 - smoothstep(4.0, 22.0, shore)) * smoothstep(0.44, 0.60, noise.g + (1.0 - shore / 22.0) * 0.12);
	// The last wave comes up the sand and goes back. Behind its thin edge of foam, the sand shows through.
	float swash = 0.09 + 0.075 * sin(TIME * 0.55 + wide.r * 25.0 + (noise.r - 0.5) * 3.0) + (noise.a - 0.5) * 0.10;
	float up_sand = depth - swash;
	float lace = smoothstep(0.0, 0.02, up_sand) * (1.0 - smoothstep(0.03, 0.13 + (noise.b - 0.5) * 0.12, up_sand));
	float foam = max(bands * 0.62, lace * (0.55 + 0.4 * smoothstep(0.35, 0.6, noise.b))) * (1.0 - river);

	// Foam at the stones of the river, and on a very low bed.
	float stir = 0.0;
	if (living && river > 0.004) {
		stir = textureLod(foam_map, at, 0.0).r * river;
	}
	float rapid = (1.0 - smoothstep(0.25, 0.7, depth)) * (1.0 - beside) * 0.5;
	float broken = max(stir, rapid);
	// Without the lines of the flow, the waves break the foam. Else a ford is one pale area.
	float pieces = living ? (lines - 0.5) * 2.6 + (waves.x + waves.y) * 0.5 : (waves.x + waves.y) * 2.4 - 0.06;
	foam = max(foam, smoothstep(0.08, 0.35, broken) * smoothstep(0.40, 0.72, broken + pieces) * 0.55 * river);
	float ford = ford_at(place.xz);
	foam = ford_foam(foam, ford, waves);

	vec3 up = normalize(vec3(waves.x, 1.35, waves.y));
	NORMAL = normalize((VIEW_MATRIX * vec4(up, 0.0)).xyz);
	color = mix(color, vec3(dot(color, vec3(0.3, 0.5, 0.2))), winter() * 0.3);
	vec3 body = painted(mix(color, FOAM, foam));
	// The orange light makes sand of all that is pale. So in the evening the low water hides its bed earlier, and it
	// takes a colder color.
	float low_sun = 1.0 - smoothstep(0.05, 0.42, abs(sun_way.y));
	float evening = low_sun * (1.0 - night);
	float edge = mix(smoothstep(0.0, 0.03, up_sand), smoothstep(0.0, 0.10, level), river);
	float clear = 1.0 - exp(-max(mix(up_sand, seen_level, river), 0.0) * mix(0.9 + 3.0 * evening, 1.9 + 1.6 * evening, river));
	ALPHA = max(mix(0.10, 0.97, clear), foam);
	ROUGHNESS = mix(0.17 + 0.12 * smoothstep(100.0, 900.0, far), 0.9, foam);

	// The water shows the sky. It shows more of it at a flat angle, and when the sun is low.
	vec3 way = normalize(place - CAMERA_POSITION_WORLD);
	vec3 surface = normalize(up * vec3(0.6, 1.0, 0.6));
	vec3 mirror = reflect(way, surface);
	SPECULAR = mix(mix(0.34, mix(0.20, 0.32, river), evening), 0.1, foam);
	vec2 light_way = normalize(mix(sun_way.xz, moon_way.xz, night));
	// The gold lies towards the sun. On the other side, orange over blue is only grey.
	float to_sun = smoothstep(0.1, 0.95, dot(normalize(way.xz + vec2(0.0001)), light_way));
	// A person expects the gold of the horizon also in a view from above, where the true mirror shows the dark top.
	mirror.y = abs(mirror.y) * (1.0 - 0.4 * low_sun * to_sun) + 0.05;
	// At sunset and at night, each small wave takes the light on one side. So the water glows, and it stays blue between
	// the waves. From above, a water that is all gold looks like a road of earth.
	float side = smoothstep(-0.12, 0.34, dot(waves, light_way) + (lines - 0.5) * 0.5);
	side *= side;
	float share = 0.05 + max(low_sun, night * 0.6) * side * mix(0.28, 0.02 + 0.28 * to_sun, river) * (1.0 - 0.6 * smoothstep(150.0, 450.0, far)) + 0.68 * pow(1.0 - clamp(dot(-way, surface), 0.0, 1.0), 4.0);
	share *= 1.0 - foam * 0.8;
	mirror = normalize(mirror);
	vec3 above = sky_color(mirror);
	float gold = low_sun * sky_glow.a * mix(1.0, 0.05 + 0.95 * to_sun, 0.45 + 0.55 * river) * (0.04 + 0.96 * side) * (1.0 - 0.75 * smoothstep(120.0, 420.0, far));
	above = mix(above, sky_glow.rgb * vec3(1.5, 2.1, 1.6), gold);
	above *= mix(1.0, 0.3 + side * 1.9, night * 0.8);
	if (living && shore < 26.0) {
		float dark = bank_in_mirror(place, mirror) * (1.0 - smoothstep(16.0, 26.0, shore)) * (1.0 - smoothstep(250.0, 600.0, far));
		above = mix(above, LEAVES * (0.25 + sky_middle * 2.2), dark * 0.95);
	}
	ALBEDO = seen(body) * (1.0 - share) * mix(vec3(1.0), mix(mix(vec3(0.36, 1.15, 1.75), vec3(0.50, 0.86, 1.0), smoothstep(0.3, 3.0, depth)), vec3(0.40, 1.45, 2.0), river), evening * (1.0 - foam));
	EMISSION = above * share + body * lamp_light(place.xz);
	ALPHA = max(ALPHA, share) * edge;
	ALPHA = ford_clear(ALPHA, ford, foam, share, depth);
	FOG = haze(place, CAMERA_POSITION_WORLD, mist_at(place, shape * known, 0.0));
}
