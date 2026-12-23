shader_type sky;

// A painted sky: warm at the horizon, blue at the top, with soft clouds. It does not move, so Godot draws the light
// that it gives only one time.
uniform sampler2D clouds : repeat_enable, filter_linear_mipmap;

const vec3 TOP = vec3(0.07, 0.24, 0.54);
const vec3 MIDDLE = vec3(0.27, 0.53, 0.78);
const vec3 HORIZON = vec3(0.74, 0.80, 0.80);
const vec3 GLOW = vec3(1.0, 0.66, 0.34);
const vec3 CLOUD = vec3(1.0, 0.94, 0.84);
const vec3 CLOUD_SHADE = vec3(0.64, 0.68, 0.78);

void sky() {
	float rise = max(EYEDIR.y, 0.0);
	vec3 color = mix(HORIZON, MIDDLE, smoothstep(0.0, 0.16, rise));
	color = mix(color, TOP, smoothstep(0.12, 0.8, rise));
	float sun = max(dot(EYEDIR, LIGHT0_DIRECTION), 0.0);
	float side = dot(normalize(EYEDIR.xz), normalize(LIGHT0_DIRECTION.xz)) * 0.5 + 0.5;
	color = mix(color, vec3(1.0, 0.80, 0.56), pow(side, 3.0) * 0.75 * (1.0 - smoothstep(0.0, 0.28, rise)));
	color += GLOW * pow(sun, 18.0) * 0.4;
	if (!AT_CUBEMAP_PASS && rise > 0.0) {
		vec2 at = EYEDIR.xz / (rise + 0.13);
		vec2 toward = normalize(LIGHT0_DIRECTION.xz) * 0.16;
		float shape = texture(clouds, at * 0.085).r * 0.62 + texture(clouds, at * 0.30 + 0.3).g * 0.26 + texture(clouds, at * 0.9).b * 0.12;
		float next = texture(clouds, (at + toward) * 0.085).r * 0.7 + texture(clouds, (at + toward) * 0.30 + 0.3).g * 0.3;
		float cover = smoothstep(0.49, 0.58, shape) * smoothstep(0.004, 0.05, rise);
		vec3 cloud = mix(CLOUD_SHADE, CLOUD, smoothstep(-0.06, 0.08, shape - next + 0.02));
		cloud += GLOW * pow(sun, 6.0) * 0.4;
		color = mix(color, cloud, cover * 0.85);
		color += vec3(1.0, 0.85, 0.6) * smoothstep(0.9993, 0.9998, sun) * 6.0;
	}
	COLOR = color;
}
