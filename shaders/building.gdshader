shader_type spatial;
render_mode cull_back, diffuse_burley, specular_schlick_ggx;

// Night building facade from CC0 photo textures (ambientCG): colour, normal and
// lit-window emission, tiled in metres so every building keeps a true scale.
// Adds street grime at the base and rain streaks / wet sheen on the walls.

uniform sampler2D facade_colour : source_color, filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D facade_normal : hint_normal, filter_linear_mipmap_anisotropic, repeat_enable;
uniform sampler2D facade_emission : source_color, filter_linear_mipmap_anisotropic, repeat_enable;
uniform bool has_emission = false;
uniform sampler2D roof_colour_tex : source_color, filter_linear_mipmap, repeat_enable;
uniform vec2 tile_metres = vec2(12.0, 12.0);
uniform vec3 tint : source_color = vec3(1.0);
uniform vec3 window_glow : source_color = vec3(1.0, 0.86, 0.6);
uniform float glow_energy = 1.6;
uniform float lit_ratio = 0.35;
uniform float building_height = 20.0;
uniform float seed = 0.0;

varying vec3 local_pos;
varying vec3 local_normal;

void vertex() {
	local_pos = VERTEX;
	local_normal = NORMAL;
}

float hash(vec2 p) {
	return fract(sin(dot(p, vec2(127.1, 311.7)) + seed * 17.3) * 43758.5453);
}

void fragment() {
	bool is_wall = abs(local_normal.y) < 0.5;
	if (is_wall) {
		float horiz = abs(local_normal.x) > 0.5 ? local_pos.z : local_pos.x;
		float vert = local_pos.y + building_height * 0.5;
		vec2 uv = vec2(horiz / tile_metres.x + seed, -vert / tile_metres.y);
		vec3 col = texture(facade_colour, uv).rgb * tint;
		// Grime and wet darkening near the pavement, rain streaks running down.
		float base = smoothstep(4.0, 0.0, vert);
		float streak = smoothstep(0.55, 1.0, hash(vec2(floor(horiz * 1.7), 3.0))) * 0.35;
		col *= mix(1.0, 0.55, base) * (1.0 - streak * 0.5);
		ALBEDO = col;
		NORMAL_MAP = texture(facade_normal, uv).rgb;
		ROUGHNESS = mix(0.55, 0.3, base + streak);
		SPECULAR = 0.6;
		if (has_emission) {
			// Only some windows are lit: switch whole texture tiles on or off.
			vec2 cell = floor(uv * vec2(3.0, 4.0));
			float on = step(hash(cell), lit_ratio);
			vec3 e = texture(facade_emission, uv).rgb;
			EMISSION = e * window_glow * glow_energy * on;
		}
	} else {
		vec2 uv = local_pos.xz / 9.0;
		ALBEDO = texture(roof_colour_tex, uv).rgb * 0.45;
		ROUGHNESS = 0.4;
	}
}
