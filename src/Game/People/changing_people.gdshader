shader_type spatial;
render_mode specular_disabled, cull_disabled;

// Only while a person changes the detail, because leaving points out costs time.
#define MIXED
#include "people.gdshaderinc"
