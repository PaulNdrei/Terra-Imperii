shader_type spatial;
render_mode specular_disabled, cull_disabled;

// Only for a plant that changes its detail at this moment, because leaving points out costs time.
#define NEAR
#define MIXED
#include "foliage.gdshaderinc"
