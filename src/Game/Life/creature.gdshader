shader_type spatial;
render_mode specular_disabled, cull_disabled;

// Every animal. The code gives the place and four numbers, and this shader moves the wings, the legs and the head.
// The numbers: the time of the movement, its strength, how much a wing is folded or a head is down, and the bend.
#include "res://Land/common.gdshaderinc"

// The place where the neck starts.
uniform vec3 neck;

// For a sheep, the last number is not the bend. It says how much of the wool is gone.
uniform float wool = 0.0;

varying vec3 place;
varying float cloud;

void vertex() {
	float beat = INSTANCE_CUSTOM.r;
	float strength = INSTANCE_CUSTOM.g;
	float fold = INSTANCE_CUSTOM.b;
	float bend = INSTANCE_CUSTOM.a;
	if (UV.y > 0.9) {
		float angle = 0.10 + sin(beat) * 0.85 * strength + UV.x * 0.45 * cos(beat) * strength;
		float side = sign(VERTEX.x);
		float reach = abs(VERTEX.x);
		VERTEX.x = side * reach * cos(angle);
		VERTEX.y += reach * sin(angle);
		// A closed wing lies along the body.
		VERTEX = mix(VERTEX, vec3(side * reach * 0.22, VERTEX.y * 0.4, VERTEX.z * 0.7 + UV.x * reach * 0.75), fold);
	} else if (UV.y > 0.5) {
		float angle = fold * 1.75;
		vec3 from = VERTEX - neck;
		VERTEX = neck + vec3(from.x, from.y * cos(angle) + from.z * sin(angle), from.z * cos(angle) - from.y * sin(angle));
	} else if (UV.y > 0.2) {
		// The legs that are across from each other move together.
		float side = sign(VERTEX.x * VERTEX.z);
		float down = max(neck.y * 0.86 - VERTEX.y, 0.0);
		VERTEX.z += sin(beat + side * 1.571) * down * 0.62 * strength;
		VERTEX.y += max(cos(beat + side * 1.571), 0.0) * down * 0.16 * strength;
	} else if (UV.y > 0.05) {
		// The wool, around the middle of the body.
		vec3 body = vec3(0.0, neck.y, VERTEX.z * 0.86);
		VERTEX = mix(VERTEX, body + (VERTEX - body) * 0.68, bend * wool);
	}
	VERTEX.y -= VERTEX.z * VERTEX.z * bend * (1.0 - wool);
	place = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
	cloud = cloud_light(place.xz);
}

void fragment() {
	if (is_out_of_sight(FRAGCOORD.xy, place.xz)) {
		discard;
	}
	NORMAL = FRONT_FACING ? normalize(NORMAL) : -normalize(NORMAL);
	vec3 paint = painted(clamp(COLOR.rgb, 0.0, 1.0));
	ALBEDO = seen(paint);
	ROUGHNESS = 1.0;
	EMISSION = paint * lamp_light(place.xz) * 0.6;
	FOG = air_at(place, CAMERA_POSITION_WORLD);
}

void light() {
	if (LIGHT_IS_DIRECTIONAL) {
		DIFFUSE_LIGHT += soft_light(NORMAL, LIGHT) * ATTENUATION * cloud * LIGHT_COLOR / PI;
	}
}
