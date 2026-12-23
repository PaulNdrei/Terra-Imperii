shader_type spatial;
render_mode specular_disabled;

#include "res://Land/common.gdshaderinc"

// The way down the hill, so that the rows follow lines of equal height.
uniform vec2 across = vec2(0.0, 1.0);
uniform float row_width = 0.8;
uniform float rows = 1.0;
uniform vec4 earth : source_color = vec4(0.52, 0.36, 0.23, 1.0);
uniform vec4 crumbs : source_color = vec4(0.68, 0.50, 0.33, 1.0);

varying vec3 place;
varying float cloud;

void vertex() {
	place = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
	cloud = cloud_light(place.xz);
}

void fragment() {
	vec4 small = texture(noise_map, place.xz / 7.0);
	vec4 tiny = texture(noise_map, place.xz / 2.1);
	float inside = COLOR.a + (small.r - 0.5) * 0.35 + (tiny.g - 0.5) * 0.12;
	if (inside < 0.5) {
		discard;
	}
	float row = mix(small.g + 0.1, abs(fract(dot(place.xz, across) / row_width) - 0.5) * 2.0, rows);
	vec3 color = mix(earth.rgb * 0.80, crumbs.rgb, smoothstep(0.15, 0.95, row + (tiny.b - 0.5) * 0.5));
	color *= 0.86 + small.b * 0.28;
	color = mix(crumbs.rgb * 0.92, color, smoothstep(0.5, 0.62, inside));
	ALBEDO = color;
	ROUGHNESS = 1.0;
}

void light() {
	float sun = mix(soft_light(NORMAL, LIGHT), dot(NORMAL, LIGHT) * 1.55 - 0.20, 0.6);
	DIFFUSE_LIGHT += max(sun, 0.0) * ATTENUATION * cloud * LIGHT_COLOR / PI;
}
