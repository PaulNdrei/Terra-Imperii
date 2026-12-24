shader_type spatial;
render_mode specular_disabled;

// Only for a thing near the camera, because leaving points out costs time.
#define FADES
#include "thing.gdshaderinc"
