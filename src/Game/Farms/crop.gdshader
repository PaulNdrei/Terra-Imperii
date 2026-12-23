shader_type spatial;
render_mode specular_disabled, cull_disabled;

#include "res://Land/common.gdshaderinc"

// The custom value of a plant: red is its growth, green is a random number.
varying float growth;
varying float high;
varying float cloud;
varying float odd;
varying vec3 place;

const vec3 SPROUT = vec3(0.42, 0.62, 0.22);
const vec3 GREEN = vec3(0.38, 0.55, 0.20);
const vec3 GOLD = vec3(0.93, 0.74, 0.32);

void vertex() {
	growth = INSTANCE_CUSTOM.r;
	odd = INSTANCE_CUSTOM.g;
	high = VERTEX.y;
	vec3 root = MODEL_MATRIX[3].xyz;
	cloud = cloud_light(root.xz);
	float tall = growth <= 0.0 ? 0.0 : 0.16 + 0.84 * smoothstep(0.1, 0.95, growth);
	VERTEX *= vec3(0.5 + 0.5 * tall, tall * (0.85 + odd * 0.3), 0.5 + 0.5 * tall) * step(0.001, growth);
	// Far away, each plant goes into its row: see `PlantRange` in `FieldView.cs`.
	VERTEX *= 1.0 - smoothstep(265.0, 330.0, distance(root, CAMERA_POSITION_WORLD));
	// The ears are heavy when the grain is ripe.
	VERTEX.x += COLOR.a * 0.10 * smoothstep(0.7, 1.0, growth);

	float gust = texture(noise_map, root.xz / 60.0 - TIME * 0.05).g;
	float wave = sin(TIME * 1.7 + root.x * 0.35 + root.z * 0.2) * 0.5 + gust * 1.3;
	VERTEX.x += wave * 0.10 * VERTEX.y * VERTEX.y;
	place = root;
}

void fragment() {
	float ripe = smoothstep(0.62, 0.98, growth + (odd - 0.5) * 0.12);
	vec3 color = mix(mix(SPROUT, GREEN, smoothstep(0.1, 0.5, growth)), GOLD, ripe);
	color *= 0.62 + 0.5 * smoothstep(0.0, 0.7, high) + (odd - 0.5) * 0.14;
	color = mix(color, color * vec3(1.12, 0.98, 0.80), COLOR.a * ripe);
	vec3 paint = painted(clamp(color, 0.0, 1.0));
	ALBEDO = seen(paint);
	EMISSION = paint * lamp_light(place.xz);
	FOG = air_at(place, CAMERA_POSITION_WORLD);
	NORMAL = normalize(mix(FRONT_FACING ? NORMAL : -NORMAL, (VIEW_MATRIX * vec4(0.0, 1.0, 0.0, 0.0)).xyz, 0.6));
	ROUGHNESS = 1.0;
}

void light() {
	float through = pow(max(dot(-VIEW, LIGHT), 0.0), 3.0) * 0.4;
	DIFFUSE_LIGHT += (soft_light(NORMAL, LIGHT) + through) * ATTENUATION * cloud * LIGHT_COLOR / PI;
}
