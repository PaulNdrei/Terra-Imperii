shader_type spatial;
render_mode specular_disabled;

#include "res://Land/common.gdshaderinc"

varying float cloud;
varying vec3 place;

void vertex() {
	cloud = cloud_light(MODEL_MATRIX[3].xz);
	place = MODEL_MATRIX[3].xyz;
}

void fragment() {
	ALBEDO = painted(COLOR.rgb);
	EMISSION = ALBEDO * lamp_light(place.xz) * 0.8;
	FOG = person_air_at(place, CAMERA_POSITION_WORLD);
	ROUGHNESS = 1.0;
}

void light() {
	DIFFUSE_LIGHT += soft_light(NORMAL, LIGHT) * ATTENUATION * cloud * LIGHT_COLOR / PI;
}
