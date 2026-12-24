shader_type spatial;
render_mode specular_disabled;

// A log that is still a part of a trunk: a whole length of it, or one half of a length that people split. While it rolls
// to its pile, it gets the form and the color of a log in a stack. At the end it is the same as in `painted.gdshader`.
#include "res://Buildings/painted.gdshaderinc"

// `GoodMeshes.cs` has the same two numbers.
const float RADIUS = 0.15;
const float LENGTH = 1.9;

// The radius of the trunk at the two ends of the log.
instance uniform vec2 thick = vec2(0.15);
// The way to the split side, in the space of the log, and the distance from the middle of the log to this side.
instance uniform vec3 split = vec3(1.0, 0.0, 0.0);
// 1 for a part of a trunk, and 0 for a log.
instance uniform float raw : hint_range(0.0, 1.0) = 0.0;
// The fresh wood of the split side shows when the trunk opens.
instance uniform float opened : hint_range(0.0, 1.0) = 0.0;
instance uniform vec3 bark = vec3(0.5);
// Each tree has its own light and warmth, and its fresh wood too.
instance uniform vec3 tint = vec3(1.0);

// The place on the cut end, from the middle of the trunk, in radii.
varying vec2 on_cut;
varying float is_end;

// The same wood as on the stump: light, with dark lines for the years, a dark heart and the bark around it.
vec3 cut_wood(float share) {
	vec3 wood = vec3(0.88, 0.73, 0.52);
	float line = 1.0 - smoothstep(0.008, 0.032, min(abs(share - 0.70), min(abs(share - 0.46), abs(share - 0.23))));
	wood = mix(wood, vec3(0.77, 0.59, 0.37), line);
	return mix(vec3(0.66, 0.48, 0.29), wood, smoothstep(0.06, 0.13, share) * (1.0 - smoothstep(0.89, 0.92, share)));
}

void vertex() {
	float radius = mix(thick.x, thick.y, clamp(VERTEX.x / LENGTH + 0.5, 0.0, 1.0));
	vec2 point = vec2(VERTEX.y - RADIUS, VERTEX.z);
	float far = length(point);
	vec2 way = far > 0.0001 ? point / far : vec2(1.0, 0.0);
	float facing = dot(way, split.xy);
	// From the middle of the log to the round side of the trunk, and to the flat side.
	float reach = split.z * facing + sqrt(max(radius * radius - split.z * split.z * (1.0 - facing * facing), 0.0));
	float flat_reach = split.z > 0.0 && facing > 0.01 ? split.z / facing : 1000.0;
	float is_split = split.z > 0.0 && facing > 0.3 && flat_reach < reach + 0.03 ? 1.0 : 0.0;
	vec2 grown = way * far * mix(1.0, min(reach, flat_reach) / RADIUS, raw);
	VERTEX = vec3(VERTEX.x, grown.x + RADIUS, grown.y);
	is_end = step(0.5, abs(NORMAL.x));
	on_cut = (grown - split.xy * split.z) / max(radius, 0.01);
	if (is_end < 0.5) {
		NORMAL = normalize(mix(NORMAL, vec3(0.0, split.xy), raw * opened * is_split * 0.8));
	}
	// The bark of a log is dark, and its ends are light.
	float is_bark = 1.0 - smoothstep(0.58, 0.66, COLOR.r);
	COLOR.rgb = mix(COLOR.rgb, bark, raw * is_bark);
	COLOR.rgb = mix(COLOR.rgb, vec3(0.85, 0.70, 0.48), raw * opened * is_bark * is_split);
	place = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
	over = place.y - MODEL_MATRIX[3].y;
	cloud = cloud_light(place.xz);
}

void fragment() {
	vec3 way = (INV_VIEW_MATRIX * vec4(NORMAL, 0.0)).xyz;
	vec3 color = mix(COLOR.rgb, cut_wood(length(on_cut)) * tint, is_end * raw);
	vec3 paint = painted(snowed(clamp(color, 0.0, 1.0), way));
	ALBEDO = warmed(seen(paint), clamp(dot(NORMAL, VIEW), 0.0, 1.0));
	EMISSION = paint * lamp_on(place, way, over);
	FOG = air_at(place, CAMERA_POSITION_WORLD);
	ROUGHNESS = 1.0;
}

void light() {
	DIFFUSE_LIGHT += soft_light(NORMAL, LIGHT) * ATTENUATION * cloud * LIGHT_COLOR / PI;
}
