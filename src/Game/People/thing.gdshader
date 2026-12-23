shader_type spatial;
render_mode specular_disabled;

#include "res://Land/common.gdshaderinc"

varying float cloud;

void vertex() {
	cloud = cloud_light(MODEL_MATRIX[3].xz);
}

void fragment() {
	ALBEDO = painted(COLOR.rgb);
	ROUGHNESS = 1.0;
}

void light() {
	DIFFUSE_LIGHT += soft_light(NORMAL, LIGHT) * ATTENUATION * cloud * LIGHT_COLOR / PI;
}
