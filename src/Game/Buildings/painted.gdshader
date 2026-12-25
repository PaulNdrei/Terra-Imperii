shader_type spatial;
render_mode specular_disabled;

#include "res://Buildings/painted.gdshaderinc"

void vertex() {
	place = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
	over = place.y - MODEL_MATRIX[3].y;
	cloud = cloud_light(place.xz);
}

void fragment() {
	vec3 way = (INV_VIEW_MATRIX * vec4(NORMAL, 0.0)).xyz;
	vec3 paint = painted(snowed(clamp(COLOR.rgb, 0.0, 1.0), way));
	ALBEDO = warmed(seen(paint), clamp(dot(NORMAL, VIEW), 0.0, 1.0));
	EMISSION = paint * lamp_on(place, way, over);
	FOG = air_at(place, CAMERA_POSITION_WORLD);
	ROUGHNESS = 1.0;
}

void light() {
	// A cloud hides the sun, but not the fire in a room.
	DIFFUSE_LIGHT += soft_light(NORMAL, LIGHT) * ATTENUATION * (LIGHT_IS_DIRECTIONAL ? cloud : 1.0) * LIGHT_COLOR / PI;
}
