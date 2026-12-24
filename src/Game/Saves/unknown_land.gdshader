shader_type canvas_item;

// The empty paper of a map to explore, on the page of a new game. It has the color of the unknown land in the game.

// The middle of the known land and its radius, as parts of the picture. A radius below zero shows the whole land.
uniform vec3 known = vec3(0.0, 0.0, -1.0);

void fragment() {
	float turn = atan(UV.y - known.y, UV.x - known.x);
	float ragged = 0.005 * sin(turn * 5.0) + 0.006 * sin(turn * 9.0 + 1.0) + 0.003 * sin(turn * 23.0);
	float away = distance(UV, known.xy) + ragged - known.z;
	vec3 paper = vec3(0.86, 0.80, 0.68) - 0.10 * (1.0 - smoothstep(0.0, 0.05, away));
	float cover = known.z < 0.0 ? 0.0 : smoothstep(-0.012, 0.012, away);
	// The color is already the one of the picture.
	COLOR.rgb = mix(COLOR.rgb, paper, cover);
}
