// The soft change of one copy between two details. The code gives each copy a mark: 0 when nothing changes, or the time
// when the change began, plus 1. The mark is below zero for the detail that goes away. See `Play/Details/DetailGroup.cs`.

global uniform float change_clock;

const float CHANGE_SECONDS = 0.4;

float change_part(float mark) {
	return clamp((change_clock - abs(mark) + 1.0) / CHANGE_SECONDS, 0.0, 1.0);
}

// The size of a thing that comes out of the ground or goes into it. When another shape takes its place, the new one is
// complete before the old one goes, so a shadow never gets a hole.
float grown(float mark) {
	float part = change_part(mark) * 2.0;
	return mark == 0.0 ? 1.0 : smoothstep(0.0, 1.0, mark > 0.0 ? part : 2.0 - part);
}

// A fine and even pattern from 0 to 1, with no visible rows.
float grain(vec2 pixel) {
	return fract(52.9829189 * fract(dot(floor(pixel), vec2(0.06711056, 0.00583715))));
}

// The new detail gets the pixels that the old one loses, so the change has no hole. A `discard` makes a material slow
// on Intel Arc, so only a material for copies that change uses this.
bool is_mixed_out(vec2 pixel, float mark) {
	return mark != 0.0 && (grain(pixel) < change_part(mark)) == (mark < 0.0);
}
