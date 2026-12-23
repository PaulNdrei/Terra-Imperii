shader_type spatial;
render_mode specular_disabled;

#include "res://Buildings/painted.gdshaderinc"

void vertex() {
	cloud = cloud_light((MODEL_MATRIX * vec4(VERTEX, 1.0)).xz);
}

void fragment() {
	if (is_hidden(FRAGCOORD.xy)) {
		discard;
	}
	ALBEDO = warmed(painted(clamp(COLOR.rgb, 0.0, 1.0)), clamp(dot(NORMAL, VIEW), 0.0, 1.0));
	ROUGHNESS = 1.0;
}

void light() {
	DIFFUSE_LIGHT += soft_light(NORMAL, LIGHT) * ATTENUATION * cloud * LIGHT_COLOR / PI;
}
