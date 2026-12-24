shader_type canvas_item;

// The empty paper of a map to explore, on the page of a new game. It has the color of the unknown land in the game.

// The middle of the known land and its radius, as parts of the picture. A radius below zero shows the whole land.
uniform vec3 known = vec3(0.0, 0.0, -1.0);

void fragment() {
	vec4 land = texture(TEXTURE, UV);
	float ragged = 0.010 * sin(atan(UV.y - known.y, UV.x - known.x) * 9.0) + 0.006 * sin(atan(UV.y - known.y, UV.x - known.x) * 23.0);
	float away = distance(UV, known.xy) + ragged - known.z;
	vec3 paper = vec3(0.86, 0.80, 0.68) - 0.10 * (1.0 - smoothstep(0.0, 0.05, away));
	float cover = known.z < 0.0 ? 0.0 : smoothstep(-0.012, 0.012, away);
	COLOR = vec4(mix(land.rgb, paper, cover), land.a) * COLOR;
}
