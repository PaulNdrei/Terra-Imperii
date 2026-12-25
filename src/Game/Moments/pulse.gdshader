shader_type spatial;
render_mode unshaded, blend_mul, depth_draw_never, depth_test_disabled, cull_front, shadows_disabled, fog_disabled;

// Light on everything at one distance from the middle. It reads the depth, so it follows hills and walls. It makes the
// colors below brighter and does not cover them, so the thing in the middle keeps its form.
uniform sampler2D depth_texture : hint_depth_texture, filter_nearest;
uniform vec4 color : source_color;
uniform float reach;
uniform float part;

varying flat vec3 middle;

void vertex() {
	middle = MODEL_MATRIX[3].xyz;
}

void fragment() {
	float depth = texture(depth_texture, SCREEN_UV).r;
	vec4 view = INV_PROJECTION_MATRIX * vec4(SCREEN_UV * 2.0 - 1.0, depth, 1.0);
	vec3 place = (INV_VIEW_MATRIX * vec4(view.xyz / view.w, 1.0)).xyz;
	float away = distance(place, middle) / reach;
	float grown = 1.0 - pow(1.0 - part, 2.5);
	float wide = 0.05 + 0.12 * grown;
	float ring = smoothstep(grown - wide, grown, away) * (1.0 - smoothstep(grown, grown + 0.015, away));
	float inside = (1.0 - smoothstep(0.0, grown, away)) * 0.25;
	ALBEDO = vec3(1.0) + color.rgb * 2.4 * (ring * 0.9 + inside) * pow(1.0 - part, 1.6) * (1.0 - smoothstep(0.85, 1.0, away));
}
