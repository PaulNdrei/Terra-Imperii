shader_type spatial;
render_mode specular_disabled, cull_disabled;

// Leaves leave a tree and go down with the wind. The home is the top of the tree, and the shape map gives the ground.
#include "res://Land/common.gdshaderinc"

uniform float strength;

varying vec3 place;
varying vec3 tint;

void vertex() {
	vec4 any = INSTANCE_CUSTOM;
	vec3 home = MODEL_MATRIX[3].xyz;
	float part = fract(TIME * (0.055 + any.g * 0.035) + any.r);
	float away = part * (7.0 + any.b * 9.0);
	float spin = any.r * 6.28;
	vec3 at = home + vec3(cos(spin), 0.0, sin(spin)) * 1.8 * (1.0 - part);
	at.xz += vec2(0.88, 0.46) * away + vec2(sin(TIME * 1.1 + any.b * 40.0), cos(TIME * 0.9 + any.b * 30.0)) * 0.9 * part;
	float ground = textureLod(shape_map, map_place(at.xz), 0.0).g + max(textureLod(shape_map, map_place(at.xz), 0.0).r, 0.0) + 0.06;
	at.y = mix(home.y, ground, min(part * 1.12, 1.0));
	float turn = TIME * (2.0 + any.g * 2.5) * step(part, 0.89) + any.b * 20.0;
	float tilt = sin(TIME * 2.7 + any.r * 30.0) * 1.1 * step(part, 0.89);
	vec3 leaf = VERTEX * 1.9 * smoothstep(0.0, 0.04, part) * (1.0 - smoothstep(0.96, 1.0, part)) * step(any.a, strength);
	leaf = vec3(leaf.x * cos(tilt) - leaf.y * sin(tilt), leaf.x * sin(tilt) + leaf.y * cos(tilt), leaf.z);
	leaf = vec3(leaf.x * cos(turn) - leaf.z * sin(turn), leaf.y, leaf.x * sin(turn) + leaf.z * cos(turn));
	VERTEX = at - home + leaf;
	place = at;
	tint = mix(vec3(0.92, 0.66, 0.20), vec3(0.82, 0.34, 0.13), any.g);
	NORMAL = vec3(0.0, 1.0, 0.0);
}

void fragment() {
	if (is_out_of_sight(FRAGCOORD.xy, place.xz)) {
		discard;
	}
	vec3 paint = painted(tint);
	ALBEDO = seen(paint);
	EMISSION = paint * lamp_light(place.xz) * 0.6;
	ROUGHNESS = 1.0;
	FOG = air_at(place, CAMERA_POSITION_WORLD);
}
