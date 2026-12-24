// How a body follows its bones. Each row of the picture is one body, with three texels for each bone.
uniform sampler2D bones : filter_nearest, repeat_disable;

// `weights` holds up to four bones: the number, and the weight as its fraction.
void follow_bones(vec4 weights, int row, inout vec3 vertex, inout vec3 normal) {
	vec4 x = vec4(0.0);
	vec4 y = vec4(0.0);
	vec4 z = vec4(0.0);
	float total = 0.0;
	for (int i = 0; i < 4; i++) {
		float weight = fract(weights[i]);
		if (weight > 0.0) {
			int texel = int(weights[i]) * 3;
			x += texelFetch(bones, ivec2(texel, row), 0) * weight;
			y += texelFetch(bones, ivec2(texel + 1, row), 0) * weight;
			z += texelFetch(bones, ivec2(texel + 2, row), 0) * weight;
			total += weight;
		}
	}
	vec4 from = vec4(vertex, 1.0);
	vertex = vec3(dot(x, from), dot(y, from), dot(z, from)) / total;
	normal = normalize(vec3(dot(x.xyz, normal), dot(y.xyz, normal), dot(z.xyz, normal)));
}
