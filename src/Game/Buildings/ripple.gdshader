shader_type spatial;
render_mode depth_draw_never, shadows_disabled, specular_disabled;

// Small waves around a pile in the water. UV goes from -1 to 1 around the pile.
#include "res://Land/common.gdshaderinc"

varying vec3 place;

void vertex() {
	place = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
}

void fragment() {
	float far = length(UV);
	float any = texture(noise_map, place.xz / 5.0 + TIME * 0.03).r - 0.5;
	float ring = smoothstep(0.55, 1.0, sin(far * 17.0 - TIME * 2.4 + any * 5.0));
	float near = 1.0 - smoothstep(0.17, 0.30, far + any * 0.08);
	float fade = 1.0 - smoothstep(0.35, 1.0, far + any * 0.25);
	ALBEDO = seen(painted(vec3(0.93, 0.97, 0.95)));
	ALPHA = max(ring * 0.34, near * 0.55) * fade;
	ROUGHNESS = 1.0;
	FOG = haze(place, CAMERA_POSITION_WORLD, 0.0);
}
