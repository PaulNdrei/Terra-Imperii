shader_type spatial;
render_mode specular_disabled, cull_disabled;

// Only for the near crowns that lose their leaves or get new ones at this moment, because leaving points out costs time.
#define NEAR
#define MIXED
#define THINS
#include "foliage.gdshaderinc"
