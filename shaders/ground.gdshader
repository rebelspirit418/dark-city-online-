shader_type spatial;
render_mode cull_back, diffuse_burley, specular_schlick_ggx;

// Wet night asphalt: CC0 photo asphalt (ambientCG) with its normal map, lane
// markings painted procedurally on the road grid, and rain puddles that turn
// into mirrors (screen-space reflections pick up lamps and windows).

uniform sampler2D asphalt_tex : source_color, filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D asphalt_normal : hint_normal, filter_linear_mipmap_anisotropic, repeat_enable;
uniform float asphalt_tile = 6.0;
uniform vec3 paint_colour : source_color = vec3(0.78, 0.78, 0.72);
uniform float block_size = 46.0;
uniform float world_extent = 322.0;
uniform float line_width = 0.16;
uniform float dash_length = 4.0;
uniform float dash_gap = 4.0;
uniform float wetness = 1.0;

varying vec3 world_pos;

void vertex() {
	world_pos = (MODEL_MATRIX * vec4(VERTEX, 1.0)).xyz;
}

float centreline_distance(float v) {
	float f = mod(v + world_extent * 0.5, block_size);
	return min(f, block_size - f);
}

float dash(float along) {
	float period = dash_length + dash_gap;
	return step(mod(along, period), dash_length);
}

float hash(vec2 p) { return fract(sin(dot(p, vec2(12.9898, 78.233))) * 43758.5453); }
float noise(vec2 p) {
	vec2 i = floor(p);
	vec2 f = fract(p);
	vec2 u = f * f * (3.0 - 2.0 * f);
	return mix(mix(hash(i), hash(i + vec2(1, 0)), u.x), mix(hash(i + vec2(0, 1)), hash(i + vec2(1, 1)), u.x), u.y);
}

void fragment() {
	float dx = centreline_distance(world_pos.x);
	float dz = centreline_distance(world_pos.z);
	float paint = 0.0;
	if (dx < line_width) { paint = max(paint, dash(world_pos.z)); }
	if (dz < line_width) { paint = max(paint, dash(world_pos.x)); }
	if (dx < 6.0 && dz < 6.0) { paint = 0.0; }

	vec2 uv = world_pos.xz / asphalt_tile;
	vec3 asphalt = texture(asphalt_tex, uv).rgb * 0.55;

	// Puddles: low noise patches, flat and mirror-like.
	float n = noise(world_pos.xz * 0.12) * 0.65 + noise(world_pos.xz * 0.45) * 0.35;
	float puddle = smoothstep(0.58, 0.68, n) * wetness;

	vec3 col = mix(asphalt, paint_colour * 0.8, paint);
	col *= mix(1.0, 0.55, puddle);
	ALBEDO = col;
	NORMAL_MAP = mix(texture(asphalt_normal, uv).rgb, vec3(0.5, 0.5, 1.0), puddle);
	ROUGHNESS = mix(mix(0.38, 0.5, paint), 0.03, puddle) * mix(1.0, 0.75, wetness);
	SPECULAR = 0.65;
}
