// The look of every plant with a mesh. A shader that defines NEAR also hides a tree in front of the camera. With FALLING,
// it is a tree that falls: it has no foot, and first the branches and then the trunk go away.
#include "common.gdshaderinc"
#include "change.gdshaderinc"

varying vec3 place;
varying float leaf;
varying float cloud;
varying vec3 turned;
varying float mist;
// The light of a lamp is on the ground, so the top of a tree gets less of it.
varying float lamp_part;
// 1 for a tree that loses its leaves in winter.
varying float falls;
#ifdef NEAR
varying float gone;
#endif
#ifdef MIXED
varying flat float mark;
#endif
#ifdef FALLING
// The height of the cut. `Land/StumpMeshes.cs` has the same number.
uniform float cut = 0.62;
uniform float stripped = 0.0;
uniform float gone_part = 0.0;
// 1 at the last blow: a tree that was hidden for the camera comes back softly.
uniform float hides = 0.0;
varying vec3 spot;
varying float branch;
#endif

float any_of(vec3 root) {
	return fract(root.x * 3.7 + root.z * 5.3);
}

void vertex() {
	vec3 root = MODEL_MATRIX[3].xyz;
	place = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
	leaf = COLOR.a;
	// The mark in UV.y is 1 for a petal and 0.5 for the middle of a flower.
	COLOR.rgb = UV.y > 0.75 ? INSTANCE_CUSTOM.rgb : UV.y > 0.25 ? mix(INSTANCE_CUSTOM.rgb, vec3(1.0, 0.86, 0.45), 0.6) : COLOR.rgb;
	falls = UV.y > 0.1 && UV.y < 0.24 ? 1.0 : 0.0;
	// A flower opens in spring and goes away in autumn. No two flowers do it at the same moment.
	bool flower = INSTANCE_CUSTOM.r > 0.0;
	VERTEX *= flower ? smoothstep(any_of(root) * 0.5, any_of(root) * 0.5 + 0.5, bloom()) : 1.0;
#ifdef MIXED
	mark = INSTANCE_CUSTOM.a;
#else
	VERTEX *= grown(INSTANCE_CUSTOM.a);
#endif
	float any = any_of(root);
	float is_limb = step(0.14, UV.y) * step(UV.y, 0.18);
	float bare = falls * winter() * (1.0 - is_limb);
#ifdef FALLING
	spot = VERTEX;
	branch = max(step(0.5, COLOR.a), is_limb);
	// The branches come nearer to the trunk while they go away.
	VERTEX.xz *= 1.0 - branch * stripped * 0.45;
#endif
	bare *= step(0.1, leaf);
	// The crown of a near tree goes away while its limbs grow. A far tree only gets thinner. TreeMeshes gives the marks.
	float back = max(bare * (UV.y < 0.13 ? 1.0 : 0.26), is_limb * falls * (1.0 - smoothstep(0.0, 0.8, winter())));
	VERTEX = mix(VERTEX, vec3(0.0, 3.3, 0.0), back);
	vec3 gold = mix(vec3(0.86, 0.62, 0.20), vec3(0.78, 0.34, 0.14), smoothstep(0.35, 0.75, any));
	float light_part = dot(COLOR.rgb, vec3(0.4, 0.5, 0.1));
	float turning = falls * leaf * smoothstep(any * 0.45, any * 0.45 + 0.5, autumn());
	COLOR.rgb = mix(COLOR.rgb, gold * (0.35 + light_part * 1.35), turning);
	COLOR.rgb = mix(COLOR.rgb, vec3(0.56, 0.48, 0.42) * (0.5 + light_part), bare);
	COLOR.rgb = mix(COLOR.rgb, vec3(light_part) * vec3(0.96, 1.0, 0.92), leaf * winter() * 0.28 * (1.0 - falls));
	cloud = cloud_light(root.xz);

	// A slow wave of wind goes over the land, and each leaf also shakes a little.
	float gust = 0.35 + texture(noise_map, root.xz / 130.0 - TIME * 0.035).g;
	float beat = TIME * 1.5 + root.x * 0.21 + root.z * 0.13;
	vec3 push = vec3(sin(beat) + 0.6, 0.0, sin(beat * 0.8 + 1.7) * 0.6) * 0.075 * gust;
	push += vec3(sin(TIME * 4.1 + place.x * 2.3 + place.y), 0.0, cos(TIME * 3.7 + place.z * 2.1)) * 0.018 * gust;
	push *= UV.x * step(0.01, leaf);
	turned = mat3(MODEL_MATRIX) * NORMAL;
	lamp_part = 0.85 * exp(-max(place.y - root.y, 0.0) * 0.16);
	mist = mist_at(vec3(root.x, place.y, root.z), textureLod(shape_map, map_place(root.xz), 0.0), place.y - root.y);

#ifdef NEAR
	// A tree between the player and the city goes away. At eye level it stays, because then the player is in the wood.
	vec3 eye = CAMERA_POSITION_WORLD - root;
	gone = smoothstep(2.8, 3.6, eye.y) * (1.0 - smoothstep(9.0, 15.0, length(eye - vec3(0.0, 5.0, 0.0))));
#ifdef FALLING
	gone *= hides;
#endif
	VERTEX *= gone > 0.98 ? 0.0 : 1.0;
#endif
	VERTEX += (push * mat3(MODEL_MATRIX)) / dot(MODEL_MATRIX[1].xyz, MODEL_MATRIX[1].xyz);
}

void fragment() {
#ifdef NEAR
	// It loses more and more points, in a fine and even pattern.
	if (gone > 0.01 && grain(FRAGCOORD.xy) < gone) {
		discard;
	}
#endif
#ifdef FALLING
	// The leaves go in groups, not in an even pattern.
	float group = smoothstep(0.28, 0.72, texture(noise_map, spot.xy * 0.33 + spot.z * 0.21).g) * 0.8 + grain(FRAGCOORD.xy) * 0.2;
	if ((branch < 0.5 && spot.y < cut) || (branch > 0.5 ? stripped : gone_part) > group) {
		discard;
	}
#endif
#ifdef MIXED
	if (is_mixed_out(FRAGCOORD.xy, mark)) {
		discard;
	}
#endif
	// The back of a leaf gets the light of its front.
	vec3 normal = normalize(NORMAL);
	NORMAL = FRONT_FACING ? normal : -normal;
	float far = length(VERTEX);
	vec3 face = normalize(cross(dFdy(VERTEX), dFdx(VERTEX)));
	face *= dot(face, NORMAL) < 0.0 ? -1.0 : 1.0;
	NORMAL = normalize(mix(NORMAL, face, 0.32 * (1.0 - smoothstep(50.0, 160.0, far))));

	// Dabs of light and dark, as from a brush.
	vec3 side = abs(turned);
	vec2 around = side.y > max(side.x, side.z) ? place.xz : side.x > side.z ? place.zy : place.xy;
	float dabs = texture(noise_map, around / 6.0).b * 0.5 + texture(noise_map, around / 2.6 + 0.3).g * 0.5;
	float dab = smoothstep(0.38, 0.62, dabs) * smoothstep(0.1, 0.4, leaf);
	vec3 color = COLOR.rgb * mix(0.88, 1.12, dab);
	color.r += dab * 0.025 * step(0.1, leaf);
	// Snow lies on the top of the leaves.
	float up = normalize(turned).y;
	color = mix(color, SNOW, snow(0.62 + up * 0.36, place.y, dabs) * smoothstep(0.0, 0.5, up));
	vec3 paint = painted(clamp(color, 0.0, 1.0));
	ALBEDO = seen(paint);
	ROUGHNESS = 1.0;
	EMISSION = paint * lamp_light(place.xz) * lamp_part;
	FOG = haze(place, CAMERA_POSITION_WORLD, mist);
}

void light() {
	// The picture of the lamps already gives the light of the lamps.
	if (LIGHT_IS_DIRECTIONAL) {
		float sun = soft_light(NORMAL, LIGHT);
		// Leaves let some light pass, so a tree in front of the sun has a warm border.
		float through = pow(max(dot(-VIEW, LIGHT), 0.0), 3.0) * 0.5 * smoothstep(0.1, 0.4, leaf);
		DIFFUSE_LIGHT += (sun + through) * ATTENUATION * cloud * LIGHT_COLOR / PI;
	}
}
