shader_type spatial;
render_mode specular_disabled;

#include "res://Land/common.gdshaderinc"

// The picture of a button shows a clear summer day at each hour.
uniform bool is_photo = false;

varying vec3 place;
varying float cloud;

const vec3 EARTH = vec3(0.60, 0.46, 0.30);
const vec3 DARK = vec3(0.45, 0.34, 0.22);
const vec3 MUD = vec3(0.36, 0.32, 0.21);
const vec3 GRASS = vec3(0.50, 0.58, 0.25);

void vertex() {
	place = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
	cloud = cloud_light(place.xz);
}

void fragment() {
	vec4 small = texture(noise_map, place.xz / 7.0);
	vec4 tiny = texture(noise_map, place.xz / 2.1);
	// The first UV is the distance to the middle of the ditch, and the second one the height over the water.
	if (UV.x + (small.r - 0.5) * 0.5 > 1.36) {
		discard;
	}
	vec3 color = mix(EARTH, DARK, smoothstep(0.3, 0.8, tiny.g * 0.6 + small.b * 0.4) * 0.6);
	color = mix(MUD, color, smoothstep(-0.04, 0.22, UV.y + (small.g - 0.5) * 0.12));
	// Green plants stand along the water.
	color = mix(color, season_grass(GRASS, small.b), smoothstep(0.98, 1.16, UV.x + (tiny.r - 0.5) * 0.3) * 0.85);
	color *= 0.90 + small.r * 0.2;
	vec3 way = (INV_VIEW_MATRIX * vec4(NORMAL, 0.0)).xyz;
	// The top of the bank is soft ground, so the snow lies there as beside it.
	float up = mix(way.y, 1.0, smoothstep(0.98, 1.12, UV.x));
	color = mix(color, SNOW, snow(up, place.y, small.b * 0.7 + small.r * 0.3) * smoothstep(0.02, 0.2, UV.y) * (is_photo ? 0.0 : 0.9));
	vec3 paint = painted(color);
	ALBEDO = is_photo ? paint : seen(paint);
	EMISSION = is_photo ? vec3(0.0) : paint * lamp_light(place.xz);
	FOG = is_photo ? vec4(0.0) : air_at(place, CAMERA_POSITION_WORLD);
	ROUGHNESS = 1.0;
}

void light() {
	float sun = mix(soft_light(NORMAL, LIGHT), dot(NORMAL, LIGHT) * 1.55 - 0.20, 0.6);
	DIFFUSE_LIGHT += max(sun, 0.0) * ATTENUATION * cloud * LIGHT_COLOR / PI;
}
