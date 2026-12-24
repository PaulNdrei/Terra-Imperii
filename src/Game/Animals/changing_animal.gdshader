shader_type spatial;
render_mode specular_disabled, cull_disabled;

// Only while an animal changes the detail, because leaving points out costs time.
#define MIXED
#include "animal.gdshaderinc"
