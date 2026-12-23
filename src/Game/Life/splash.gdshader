shader_type spatial;
render_mode depth_draw_never, cull_disabled, specular_disabled, shadows_disabled;

// A ring that grows on the water, and drops that fly up and fall. INSTANCE_CUSTOM.r is the age, from 0 to 1.
varying float age;
varying float drop;

void vertex() {
	age = INSTANCE_CUSTOM.r;
	drop = step(0.01, UV2.y);
	if (drop > 0.5) {
		float time = min(age * 1.9, 1.0);
		vec3 way = vec3(cos(UV2.x), 0.0, sin(UV2.x));
		VERTEX = VERTEX * (1.0 - time) + way * UV2.y * time * 1.1 + vec3(0.0, (time - time * time) * 3.4 * UV2.y, 0.0);
		VERTEX *= step(age, 0.52);
	} else {
		VERTEX *= (0.35 + sqrt(age) * 1.6) * step(age, 0.999);
	}
	NORMAL = vec3(0.0, 1.0, 0.0);
}

void fragment() {
	float away = length(UV);
	float ring = smoothstep(0.62, 0.86, away) * (1.0 - smoothstep(0.88, 1.0, away)) + (1.0 - smoothstep(0.0, 0.55, away)) * (1.0 - smoothstep(0.0, 0.35, age)) * 0.7;
	ALBEDO = vec3(0.92, 0.97, 1.0);
	ALPHA = mix(ring * (1.0 - age) * (1.0 - age) * 0.75, 0.9, drop);
	ROUGHNESS = 1.0;
}
