shader_type canvas_item;

// The empty paper of a map to explore, on the page of a new game. The sheet keeps its worn edge and its border.

// The middle of the known land and its radius, as parts of the sheet. A radius below zero shows the whole land.
uniform vec3 known = vec3(0.0, 0.0, -1.0);
uniform vec4 paper : source_color = vec4(0.94, 0.86, 0.70, 1.0);

// From the edge of the sheet to the land, as a part of the sheet.
uniform float rim = 0.062;

float grain(vec2 at) {
	return fract(sin(dot(at, vec2(12.9898, 78.233))) * 43758.5453);
}

// Soft lines in one direction, as the leaves of the papyrus.
float leaves(vec2 at) {
	vec2 cell = floor(at);
	vec2 part = smoothstep(0.0, 1.0, fract(at));
	return mix(
		mix(grain(cell), grain(cell + vec2(1.0, 0.0)), part.x),
		mix(grain(cell + vec2(0.0, 1.0)), grain(cell + vec2(1.0, 1.0)), part.x),
		part.y);
}

void fragment() {
	float turn = atan(UV.y - known.y, UV.x - known.x);
	float ragged = 0.005 * sin(turn * 5.0) + 0.006 * sin(turn * 9.0 + 1.0) + 0.003 * sin(turn * 23.0);
	float away = distance(UV, known.xy) + ragged - known.z;
	float leaf = leaves(UV * vec2(9.0, 210.0)) + leaves(UV * vec2(160.0, 7.0)) - 1.0;
	vec3 empty = paper.rgb * (0.97 + 0.035 * leaf - 0.10 * (1.0 - smoothstep(0.0, 0.05, away)));
	vec2 room = min(UV, 1.0 - UV);
	float inside = smoothstep(rim - 0.0005, rim + 0.0015, min(room.x, room.y));
	float cover = known.z < 0.0 ? 0.0 : inside * smoothstep(-0.012, 0.012, away);
	// The color is already the one of the picture.
	COLOR.rgb = mix(COLOR.rgb, empty, cover);
}
