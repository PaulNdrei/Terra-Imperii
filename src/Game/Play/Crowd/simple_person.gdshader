shader_type spatial;
render_mode specular_disabled;

#include "res://Land/common.gdshaderinc"

// The custom value of a person: red is the progress, green the motion, blue a random number, and alpha is 1 with a load.
// The alpha of a point says which part of the body it is, and its UV says who gives the color.

varying float cloud;
varying vec3 paint;

const vec3 TUNICS[8] = {
	vec3(0.93, 0.88, 0.76), vec3(0.78, 0.36, 0.25), vec3(0.86, 0.66, 0.33), vec3(0.42, 0.52, 0.62),
	vec3(0.55, 0.60, 0.36), vec3(0.95, 0.93, 0.88), vec3(0.62, 0.42, 0.52), vec3(0.80, 0.55, 0.38)};
const vec3 SKINS[4] = {vec3(0.93, 0.72, 0.55), vec3(0.86, 0.62, 0.45), vec3(0.74, 0.51, 0.36), vec3(0.58, 0.39, 0.27)};
const vec3 HAIRS[4] = {vec3(0.22, 0.14, 0.10), vec3(0.36, 0.22, 0.13), vec3(0.52, 0.33, 0.17), vec3(0.13, 0.10, 0.10)};

vec3 bend(vec3 point, float angle, float high) {
	vec2 from = vec2(point.y - high, point.z);
	return vec3(point.x, from.x * cos(angle) + from.y * sin(angle) + high, -from.x * sin(angle) + from.y * cos(angle));
}

// A blow: slowly up, and fast down at 0.62 of the beat.
float blow(float share) {
	return share < 0.5 ? smoothstep(0.0, 0.5, share) : 1.0 - smoothstep(0.5, 0.62, share);
}

void vertex() {
	float progress = INSTANCE_CUSTOM.r;
	int motion = int(INSTANCE_CUSTOM.g + 0.5);
	float any = INSTANCE_CUSTOM.b;
	int part = int(COLOR.a * 5.0 + 0.5);
	paint = COLOR.rgb;
	if (UV.x > 0.9) {
		paint = HAIRS[int(any * 97.0) % 4] * (0.8 + COLOR.r * 0.4);
	} else if (UV.x > 0.6) {
		paint = SKINS[int(any * 41.0) % 4] * COLOR.r;
	} else if (UV.x > 0.3) {
		paint = TUNICS[int(any * 173.0) % 8] * COLOR.r;
	}

	float leg = 0.0;
	float arm_left = 0.05 * sin(TIME * 1.3 + any * 20.0);
	float arm_right = -arm_left;
	float lean = 0.0;
	float lift = 0.010 * sin(TIME * 1.6 + any * 30.0);
	if (motion == 1) {
		float swing = sin(progress * 4.3);
		leg = swing * 0.62;
		arm_left = -swing * 0.5;
		arm_right = swing * 0.5;
		lift = abs(cos(progress * 4.3)) * 0.045 - 0.02;
		lean = 0.06;
	} else if (motion == 2 || motion == 3 || motion == 4) {
		float beat = motion == 2 ? 1.25 : motion == 3 ? 1.4 : 0.75;
		float up = blow(fract(progress / beat));
		arm_right = mix(0.75, motion == 4 ? 1.9 : 2.7, up);
		arm_left = motion == 4 ? 0.5 : arm_right - 0.12;
		lean = mix(motion == 4 ? 0.25 : 0.42, -0.10, up);
		leg = 0.22;
	} else if (motion == 5) {
		float beat = fract(progress / 1.1);
		arm_right = 0.5 + sin(beat * 6.2832) * 0.7;
		arm_left = 0.9;
		lean = 0.16;
	} else if (motion == 6) {
		lean = 0.85;
		arm_right = 1.0 + sin(progress * 4.2) * 0.45;
		arm_left = 1.1;
		leg = 0.2;
	} else if (motion == 7) {
		lean = 0.75;
		arm_left = arm_right = 0.9;
	} else if (motion == 8) {
		arm_left = arm_right = 1.25 + sin(progress * 2.4) * 0.3;
		lean = 0.25 + sin(progress * 2.4 + 0.6) * 0.12;
	} else if (motion == 9) {
		arm_left = 1.1 + sin(progress * 5.0) * 0.25;
		arm_right = 1.1 - sin(progress * 5.0) * 0.25;
		lean = 0.3;
	} else if (motion == 10) {
		arm_left = 1.2 + sin(progress * 3.2) * 0.5;
		arm_right = 1.2 - sin(progress * 3.2) * 0.5;
		lean = 0.22;
	}
	if (INSTANCE_CUSTOM.a > 0.5) {
		arm_left = 1.35;
		arm_right = 1.35;
	}
	vec3 point = VERTEX;
	vec3 way = NORMAL;
	if (part == 1 || part == 2) {
		float turn = part == 1 ? leg : -leg;
		point = bend(point, turn, 0.80);
		way = bend(way, turn, 0.0);
	} else {
		if (part == 3 || part == 4) {
			float turn = part == 3 ? arm_left : arm_right;
			point = bend(point, turn, 1.32);
			way = bend(way, turn, 0.0);
		}
		point = bend(point, -lean, 0.86);
		way = bend(way, -lean, 0.0);
	}
	point.y += lift;
	VERTEX = point;
	NORMAL = way;
	cloud = cloud_light(MODEL_MATRIX[3].xz);
}

void fragment() {
	ALBEDO = painted(clamp(paint, 0.0, 1.0));
	ROUGHNESS = 1.0;
}

void light() {
	DIFFUSE_LIGHT += soft_light(NORMAL, LIGHT) * ATTENUATION * cloud * LIGHT_COLOR / PI;
}
