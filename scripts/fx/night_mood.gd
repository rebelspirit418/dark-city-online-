class_name NightMood
extends RefCounted
## Always-night, rainy, 2000s simulated-city look: heavy glow on lights and neon,
## wet reflective roads (SSR), coloured fog and a cold green colour grade.
## Call apply_environment() once, and wet_material() on road/pavement materials.

const NIGHT_MINUTE := 23.0 * 60.0 + 20.0
const FOG_DENSITY := 0.0042


static func apply_environment(env: Environment) -> void:
	env.tonemap_mode = Environment.TONE_MAPPER_ACES
	env.tonemap_exposure = 1.45
	env.tonemap_white = 6.0

	env.glow_enabled = true
	env.glow_normalized = false
	env.glow_intensity = 1.1
	env.glow_strength = 1.15
	env.glow_bloom = 0.08
	env.glow_hdr_threshold = 0.85
	env.glow_hdr_scale = 2.2
	env.glow_blend_mode = Environment.GLOW_BLEND_MODE_SCREEN
	for level in 7:
		env.set_glow_level(level, 1.0 if level >= 1 and level <= 5 else 0.0)

	env.ssr_enabled = true
	env.ssr_max_steps = 96
	env.ssr_fade_in = 0.08
	env.ssr_fade_out = 1.6
	env.ssr_depth_tolerance = 0.25

	env.ssao_enabled = true
	env.ssao_intensity = 2.2

	env.fog_enabled = true
	env.fog_light_color = Color(0.08, 0.16, 0.12)
	env.fog_light_energy = 1.0
	env.fog_density = FOG_DENSITY
	env.fog_sky_affect = 0.85
	env.fog_height = 30.0
	env.fog_height_density = 0.02

	env.volumetric_fog_enabled = true
	env.volumetric_fog_density = 0.007
	env.volumetric_fog_albedo = Color(0.7, 0.85, 0.75)
	env.volumetric_fog_emission = Color(0.006, 0.02, 0.012)
	env.volumetric_fog_length = 90.0
	env.volumetric_fog_ambient_inject = 0.3

	env.adjustment_enabled = true
	env.adjustment_contrast = 1.12
	env.adjustment_saturation = 0.85
	env.adjustment_color_correction = _grade()


## Black-green shadows, cold green mids, pale highlights: the simulated-city tint.
static func _grade() -> Texture2D:
	var g := Gradient.new()
	g.offsets = PackedFloat32Array([0.0, 0.3, 0.65, 1.0])
	g.colors = PackedColorArray([
		Color(0.0, 0.01, 0.005),
		Color(0.1, 0.24, 0.16),
		Color(0.52, 0.72, 0.58),
		Color(0.92, 1.0, 0.92),
	])
	var t := GradientTexture1D.new()
	t.gradient = g
	t.width = 256
	return t


## Night sky colours for a ProceduralSkyMaterial: no stars needed, the city glows on the horizon.
static func apply_sky(sky: ProceduralSkyMaterial) -> void:
	sky.sky_top_color = Color(0.004, 0.012, 0.008)
	sky.sky_horizon_color = Color(0.06, 0.13, 0.09)
	sky.ground_horizon_color = Color(0.06, 0.13, 0.09)
	sky.ground_bottom_color = Color(0.01, 0.02, 0.015)
	sky.sky_energy_multiplier = 1.0


## Turns a dry StandardMaterial3D into wet asphalt / pavement: darker, with a glossy clear coat
## so lamps and neon reflect in it (screen-space reflections do the rest).
static func wet_material(m: StandardMaterial3D, darken := 0.6) -> void:
	if m == null:
		return
	m.albedo_color = m.albedo_color * Color(darken, darken, darken, 1.0)
	m.roughness = 0.42
	m.metallic = 0.0
	m.metallic_specular = 0.7
	m.clearcoat_enabled = true
	m.clearcoat = 1.0
	m.clearcoat_roughness = 0.06


## Sodium street lamps: warm, strong, wide.
static func style_lamp(light: OmniLight3D) -> void:
	light.light_color = Color(1.0, 0.62, 0.3)
	light.omni_range = maxf(light.omni_range, 16.0)
	light.omni_attenuation = 1.2
	light.light_volumetric_fog_energy = 1.4
