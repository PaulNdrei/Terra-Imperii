shader_type spatial;
render_mode specular_disabled;

#include "res://Land/common.gdshaderinc"

// The picture of a button shows a clear summer day at each hour.
uniform bool is_photo = false;

// A new piece of road comes softly over the old one.
instance uniform float shown : hint_range(0.0, 1.0) = 1.0;

varying vec3 place;
varying float cloud;

const vec3 STONE = vec3(0.80, 0.74, 0.63);
const vec3 COOL = vec3(0.64, 0.61, 0.58);
const vec3 JOINT = vec3(0.45, 0.37, 0.26);

vec2 random2(vec2 cell) {
	return fract(sin(vec2(dot(cell, vec2(127.1, 311.7)), dot(cell, vec2(269.5, 183.3)))) * 43758.5453);
}

void vertex() {
	place = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
	cloud = cloud_light(place.xz);
}

void fragment() {
	vec4 small = texture(noise_map, place.xz / 7.0);
	float inside = COLOR.a + (small.r - 0.5) * 0.25;
	// Flat stones of many sides (a Voronoi pattern): the nearest and the second center give the joint.
	vec2 at = place.xz / 0.62;
	vec2 base = floor(at);
	float nearest = 9.0;
	float second = 9.0;
	vec2 own = vec2(0.0);
	for (int r = -1; r <= 1; r++) {
		for (int c = -1; c <= 1; c++) {
			vec2 cell = base + vec2(float(c), float(r));
			float apart = distance(at, cell + 0.15 + random2(cell) * 0.7);
			if (apart < nearest) {
				second = nearest;
				nearest = apart;
				own = cell;
			} else if (apart < second) {
				second = apart;
			}
		}
	}
	vec2 any = random2(own + 7.0);
	float far = length(VERTEX);
	float joint = smoothstep(0.05, 0.05 + 0.10 + far * 0.002, second - nearest);
	// The last stones at the side stand alone in the earth.
	float is_stone = joint * step(0.50 + any.x * 0.16, inside);
	if (inside < 0.42 || fract(52.9829189 * fract(dot(floor(FRAGCOORD.xy), vec2(0.06711056, 0.00583715)))) >= shown) {
		discard;
	}
	vec3 stone = mix(STONE, COOL, any.y * 0.8) * (0.86 + any.x * 0.22) * (0.94 + small.g * 0.12);
	vec3 color = mix(JOINT * (0.85 + small.b * 0.3), stone, mix(is_stone, 0.8 * step(0.5, inside), smoothstep(90.0, 260.0, far)));
	// Many feet clean the stones, so only a little snow stays.
	color = mix(color, SNOW, snow(0.92, place.y, small.b * 0.7 + small.r * 0.3) * (is_photo ? 0.0 : 0.5));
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
