shader_type spatial;
render_mode specular_disabled, cull_disabled;

// Only the nearest trees use it, because a graphics card draws slower when a shader can leave points out.
#define NEAR
#include "foliage.gdshaderinc"
