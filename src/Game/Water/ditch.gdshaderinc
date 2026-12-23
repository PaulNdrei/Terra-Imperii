// Where the ground has a hole for a canal. The picture has one pixel for each cell of the rules: the bits 1, 2, 4 and 8 say
// to which sides the ditch goes on (north, east, south and west), 16 is a cell with a ditch, and 32 is a cell beside one.
// `ChannelShape` has the same lines, so change both.
uniform sampler2D ditch_map : repeat_disable, filter_nearest;

const float DITCH_CUT = 0.95;

float line_side(vec2 at, vec2 from, vec2 to) {
	vec2 way = to - from;
	float share = clamp(dot(at - from, way) / max(dot(way, way), 0.0001), 0.0, 1.0);
	return distance(at, from + way * share);
}

bool is_ditch(vec2 place) {
	ivec2 cell = ivec2(floor(place / 2.0));
	ivec2 size = textureSize(ditch_map, 0);
	if (cell.x < 1 || cell.y < 1 || cell.x >= size.x - 1 || cell.y >= size.y - 1 || texelFetch(ditch_map, cell, 0).r < 0.03) {
		return false;
	}
	const ivec2 STEPS[4] = { ivec2(0, -1), ivec2(1, 0), ivec2(0, 1), ivec2(-1, 0) };
	for (int i = 0; i < 9; i++) {
		ivec2 other = cell + ivec2(i % 3 - 1, i / 3 - 1);
		int code = int(texelFetch(ditch_map, other, 0).r * 255.0 + 0.5);
		if ((code & 16) == 0) {
			continue;
		}
		vec2 middle = (vec2(other) + 0.5) * 2.0;
		int count = 0;
		vec2 ends[4];
		for (int side = 0; side < 4; side++) {
			if ((code & (1 << side)) != 0) {
				ends[count] = middle + vec2(STEPS[side]);
				count++;
			}
		}
		if (count == 0 && distance(place, middle) < DITCH_CUT) {
			return true;
		}
		if (count == 2) {
			if (line_side(place, ends[0], ends[1]) < DITCH_CUT) {
				return true;
			}
			continue;
		}
		for (int end = 0; end < count; end++) {
			if (line_side(place, middle, ends[end]) < DITCH_CUT) {
				return true;
			}
		}
	}
	return false;
}
