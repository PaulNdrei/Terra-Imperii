// The seasons, from one value: 0 is the first day of spring, and each season is a quarter. `Seasons.cs` has the same
// curves, so change both.
global uniform float season;

float autumn() {
	return smoothstep(0.46, 0.60, season) * (1.0 - smoothstep(0.72, 0.84, season));
}

float winter() {
	return smoothstep(0.73, 0.85, season) * (1.0 - smoothstep(0.92, 1.0, season));
}

// The gold of the leaves that fall. They keep it until the last one is gone, and in spring the new ones are green.
float gilded() {
	return season < 0.88 ? smoothstep(0.46, 0.60, season) : 0.0;
}

float spring() {
	return 1.0 - smoothstep(0.14, 0.34, season) + smoothstep(0.92, 1.0, season);
}

float summer() {
	return smoothstep(0.20, 0.36, season) * (1.0 - smoothstep(0.50, 0.62, season));
}

float bloom() {
	return 1.0 - smoothstep(0.42, 0.56, season) + smoothstep(0.96, 1.0, season);
}

const vec3 SNOW = vec3(0.90, 0.93, 0.97);

// How much snow lies on a place. `up` is 1 on flat ground. `any` is a soft noise near 0.5. The high hills get more.
float snow(float up, float height, float any) {
	float cover = winter() * (0.72 + 0.4 * smoothstep(4.0, 40.0, height));
	return smoothstep(0.34, 0.66, cover * 0.66 + (any - 0.5) * 1.1 + (up - 0.94) * 1.2) * smoothstep(0.0, 0.1, cover);
}
