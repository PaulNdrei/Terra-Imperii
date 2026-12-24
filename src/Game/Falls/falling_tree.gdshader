shader_type spatial;
render_mode specular_disabled, cull_disabled;

// A tree between the last blow and its logs. Only a few trees use it at one time, because it leaves points out.
#define NEAR
#define FALLING
#include "res://Land/foliage.gdshaderinc"
