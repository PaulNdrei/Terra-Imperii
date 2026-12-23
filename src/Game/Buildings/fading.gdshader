shader_type spatial;
render_mode specular_disabled;

#include "res://Buildings/painted.gdshaderinc"

void vertex() {
	place = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
	over = place.y - MODEL_MATRIX[3].y;
	cloud = cloud_light(place.xz);
}

void fragment() {
	if (is_hidden(FRAGCOORD.xy)) {
		discard;
	}
	vec3 way = (INV_VIEW_MATRIX * vec4(NORMAL, 0.0)).xyz;
	vec3 paint = painted(snowed(clamp(COLOR.rgb, 0.0, 1.0), way));
	ALBEDO = warmed(seen(paint), clamp(dot(NORMAL, VIEW), 0.0, 1.0));
	EMISSION = paint * lamp_on(place, way, over);
	FOG = haze(place, CAMERA_POSITION_WORLD, 0.0);
	ROUGHNESS = 1.0;
}

void light() {
	DIFFUSE_LIGHT += soft_light(NORMAL, LIGHT) * ATTENUATION * cloud * LIGHT_COLOR / PI;
}
