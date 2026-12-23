shader_type spatial;
render_mode specular_disabled;

#include "common.gdshaderinc"

varying vec3 place;
varying float cloud;

void vertex() {
	place = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
	cloud = cloud_light(place.xz);
}

void fragment() {
	vec3 face = normalize(cross(dFdy(VERTEX), dFdx(VERTEX)));
	face *= dot(face, NORMAL) < 0.0 ? -1.0 : 1.0;
	vec3 up = normalize((INV_VIEW_MATRIX * vec4(face, 0.0)).xyz);
	vec3 side = abs((INV_VIEW_MATRIX * vec4(face, 0.0)).xyz);
	vec2 around = side.y > max(side.x, side.z) ? place.xz : side.x > side.z ? place.zy : place.xy;
	float patches = texture(noise_map, around / 6.0).g;
	vec3 color = COLOR.rgb * (0.88 + patches * 0.24);
	// Moss grows on the flat parts.
	color = mix(color, vec3(0.52, 0.56, 0.28), smoothstep(0.55, 0.62, patches * 0.5 + up.y * 0.36) * 0.6);
	NORMAL = normalize(mix(normalize(NORMAL), face, 0.8));
	ALBEDO = painted(clamp(color, 0.0, 1.0));
	ROUGHNESS = 1.0;
}

void light() {
	DIFFUSE_LIGHT += soft_light(NORMAL, LIGHT) * ATTENUATION * cloud * LIGHT_COLOR / PI;
}
