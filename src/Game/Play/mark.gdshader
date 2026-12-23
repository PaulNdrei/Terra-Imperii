shader_type spatial;
render_mode unshaded, blend_mix, cull_disabled, shadows_disabled, depth_draw_never, fog_disabled;

// A soft ring, or a band when `is_band` is on. UV goes from -1 to 1. The color of the copy gives the color.
uniform bool is_band = false;
instance uniform vec4 tint : source_color = vec4(1.0);
instance uniform float strength = 1.0;

void fragment() {
	float shape;
	if (is_band) {
		float across = abs(UV.x);
		shape = smoothstep(1.0, 0.45, across) * 0.95;
	} else {
		float far = length(UV);
		float soft = fwidth(far) * 1.2;
		float ring = smoothstep(0.74 - soft - 0.04, 0.78, far) * (1.0 - smoothstep(0.92, 0.97 + soft, far));
		shape = max(ring, (1.0 - smoothstep(0.2, 0.95, far)) * 0.16);
	}
	ALBEDO = COLOR.rgb * tint.rgb;
	ALPHA = clamp(shape * COLOR.a * tint.a * strength, 0.0, 1.0);
}
