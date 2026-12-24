shader_type spatial;
render_mode specular_disabled, cull_disabled;

// Birds, fish and dolphins. The code gives the place and four numbers: the time of the movement, its strength, how much
// a wing is folded, and the bend.
#include "res://Land/common.gdshaderinc"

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
	}
	VERTEX.y -= VERTEX.z * VERTEX.z * bend;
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
