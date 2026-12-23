shader_type spatial;
render_mode unshaded, cull_disabled, shadows_disabled, fog_disabled;

// The sky is one large triangle behind the world. A normal Godot sky draws its light again after each change, and this
// sky changes in each frame.
#include "air.gdshaderinc"

uniform sampler2D clouds : repeat_enable, filter_linear_mipmap;
uniform vec3 cloud_bright;
uniform vec3 cloud_dark;
// The color and the strength of the light around the sun.
uniform vec4 halo;

global uniform float night;
global uniform float cloud_drift;
global uniform vec3 moon_way;

varying vec3 ray;

void vertex() {
	POSITION = vec4(VERTEX.xy, 0.000001, 1.0);
	vec4 to = INV_PROJECTION_MATRIX * vec4(VERTEX.xy, 0.5, 1.0);
	ray = mat3(INV_VIEW_MATRIX) * (to.xyz / to.w);
}

float hash(vec2 at) {
	return fract(sin(dot(at, vec2(127.1, 311.7))) * 43758.5453);
}

// The sky has one star in some squares of a grid on a cube around the world.
vec3 stars(vec3 way) {
	vec3 side = abs(way);
	vec3 cube = side.x > max(side.y, side.z) ? vec3(way.yz / side.x, 1.0) : side.y > side.z ? vec3(way.xz / side.y, 2.0) : vec3(way.xy / side.z, 3.0);
	vec3 total = vec3(0.0);
	for (int layer = 0; layer < 2; layer++) {
		vec2 at = cube.xy * (layer == 0 ? 46.0 : 95.0) + cube.z * 17.0 * sign(way.x + way.y);
		vec2 square = floor(at);
		float any = hash(square);
		vec2 middle = vec2(hash(square + 3.1), hash(square + 7.7)) * 0.6 + 0.2;
		float size = mix(0.05, 0.11, hash(square + 1.3)) * (layer == 0 ? 1.0 : 1.4);
		float shape = 1.0 - smoothstep(size * 0.25, size, length(fract(at) - middle));
		float beat = 0.75 + 0.25 * sin(TIME * (1.0 + any * 2.0) + any * 40.0);
		vec3 tint = mix(vec3(0.75, 0.85, 1.0), vec3(1.0, 0.88, 0.72), hash(square + 5.5));
		total += tint * shape * beat * step(layer == 0 ? 0.72 : 0.55, any) * (layer == 0 ? 1.0 : 0.4);
	}
	return total;
}

void fragment() {
	vec3 way = normalize(ray);
	float rise = max(way.y, 0.0);
	vec3 color = sky_color(way);
	float sun = max(dot(way, sun_way), 0.0);
	color += halo.rgb * halo.a * (pow(sun, 14.0) * 0.22 + pow(sun, 160.0) * 0.5);

	vec2 at = way.xz / (rise + 0.13) + cloud_drift * vec2(0.0045, 0.0022);
	float shape = texture(clouds, at * 0.085).r * 0.62 + texture(clouds, at * 0.30 + 0.3).g * 0.26 + texture(clouds, at * 0.9 + cloud_drift * 0.001).b * 0.12;
	float cover = smoothstep(0.49, 0.60, shape) * smoothstep(0.004, 0.06, rise);

	vec3 behind = stars(way) * night * smoothstep(0.02, 0.25, rise) * 1.3;
	float moon = dot(way, moon_way);
	vec3 across = normalize(cross(moon_way, vec3(0.0, 1.0, 0.0)));
	vec2 face = vec2(dot(way, across), dot(way, cross(across, moon_way))) / 0.026;
	float disc = (1.0 - smoothstep(0.93, 1.0, length(face))) * step(0.0, moon);
	// The sun lights one side of the moon, so a small part of it stays dark.
	float lit = smoothstep(-0.35, 0.15, face.x * 0.8 - face.y * 0.3 + sqrt(max(1.0 - dot(face, face), 0.0)) * 0.7);
	float marks = texture(clouds, face * 0.16 + 0.2).r;
	float up = smoothstep(-0.02, 0.06, moon_way.y);
	behind = mix(behind, vec3(1.0, 0.95, 0.82) * mix(0.75, 1.15, smoothstep(0.4, 0.6, marks)) * (0.06 + lit), disc * up * (0.12 + 0.88 * night));
	behind += vec3(0.45, 0.58, 0.85) * (pow(max(moon, 0.0), 260.0) * 0.28 + pow(max(moon, 0.0), 24.0) * 0.06) * night * up;
	color += behind * (1.0 - cover * 0.92);

	vec3 light_way = mix(sun_way, moon_way, step(0.5, night));
	vec2 toward = normalize(light_way.xz) * 0.16;
	float next = texture(clouds, (at + toward) * 0.085).r * 0.7 + texture(clouds, (at + toward) * 0.30 + 0.3).g * 0.3;
	float side = dot(normalize(way.xz + vec2(0.0001)), normalize(sun_way.xz)) * 0.5 + 0.5;
	vec3 cloud = mix(cloud_dark, mix(mix(cloud_bright, color, 0.35), cloud_bright, side), smoothstep(-0.06, 0.09, shape - next + 0.02));
	// The thin border of a cloud in front of the sun or the moon shines.
	float thin = 1.0 - smoothstep(0.52, 0.62, shape);
	cloud += halo.rgb * halo.a * pow(sun, 7.0) * (0.25 + 0.7 * thin);
	cloud += vec3(0.35, 0.42, 0.6) * pow(max(moon, 0.0), 40.0) * (0.2 + 0.6 * thin) * night * up;
	color = mix(color, cloud, cover * 0.86 * (1.0 - 0.35 * night));

	color += halo.rgb * (smoothstep(0.99915, 0.99965, sun) * 3.0 + smoothstep(0.996, 0.9997, sun) * 0.7) * (1.0 - cover * 0.6) * smoothstep(-0.01, 0.01, way.y);
	ALBEDO = color;
}
