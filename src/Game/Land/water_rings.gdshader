shader_type spatial;
render_mode depth_draw_never, specular_disabled, shadows_disabled;

#include "common.gdshaderinc"

// INSTANCE_CUSTOM: the radius of the thing as a part of the square, the strength, the pace, and any number for each one.
// A pace below zero is a thing that never moves: the river makes foam behind it, but no waves go away from it.
varying flat vec4 thing;
varying vec3 place;

void vertex() {
	thing = INSTANCE_CUSTOM;
	place = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
}

void fragment() {
	// Y goes behind the thing. The waves are long there and short in front.
	vec2 at = UV * 2.0 - 1.0;
	bool stands = thing.b < 0.0;
	float pace = abs(thing.b);
	vec2 bent = vec2(at.x, at.y > 0.0 ? at.y / (1.0 + 0.75 * pace) : at.y * (1.0 + 0.35 * pace));
	float turn = atan(at.x, at.y);
	float wave = sin(turn * 3.0 + TIME * 2.3 + thing.a * 40.0) * 0.5 + sin(turn * 5.0 - TIME * 3.1 + thing.a * 17.0) * 0.5;
	float away = (length(bent) - thing.r) / (1.0 - thing.r);

	// The line where the thing cuts the water, and two soft waves that go away from it.
	float line = (1.0 - smoothstep(0.0, 0.085 + 0.03 * wave, away)) * smoothstep(-0.16, -0.02, away);
	// One speed for all: the time times a pace that changes would move the waves many times in one moment.
	float ripple = fract(away * 2.6 - TIME * 0.75 + thing.a + wave * 0.05);
	float rings = smoothstep(0.55, 0.78, ripple) * (1.0 - smoothstep(0.80, 1.0, ripple));
	rings *= smoothstep(0.05, 0.20, away) * (1.0 - smoothstep(0.30, 0.95, away)) * (1.0 - smoothstep(0.55, 0.98, length(at))) * (0.16 + 0.20 * pace);
	if (stands) {
		vec4 noise = texture(noise_map, vec2(place.x + place.z, place.z - place.x) / 4.0 + TIME * 0.05);
		float tail = smoothstep(0.0, 0.25, at.y) * (1.0 - smoothstep(0.2, 0.95, at.y)) * (1.0 - smoothstep(thing.r * 0.5, thing.r * 1.5, abs(at.x)));
		rings = tail * smoothstep(0.56, 0.70, noise.r + noise.b * 0.2) * 0.32;
		line *= 0.55 + 0.45 * smoothstep(0.35, 0.6, noise.g);
	}
	vec2 edge = smoothstep(vec2(1.0), vec2(0.8), abs(at));

	vec3 paint = painted(vec3(0.95, 0.98, 0.96));
	ALBEDO = seen(paint);
	ALPHA = max(line * 0.55, rings) * thing.g * edge.x * edge.y;
	EMISSION = paint * lamp_light(place.xz);
	NORMAL = normalize((VIEW_MATRIX * vec4(0.0, 1.0, 0.0, 0.0)).xyz);
	ROUGHNESS = 1.0;
	FOG = air_at(place, CAMERA_POSITION_WORLD);
}
