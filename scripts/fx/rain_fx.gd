class_name RainFx
extends Node3D
## Heavy night rain that follows the active camera: falling streaks plus small
## splashes on the ground. Particles use world coordinates, so a fast car drives
## through the rain instead of dragging it along.

## 0..1 rain strength (drop count and splash count scale with it).
@export var intensity := 1.0
## Height of the rain box above the camera.
@export var height := 16.0
## Half size of the rain box around the camera.
@export var extent := 26.0

var _drops: GPUParticles3D
var _splashes: GPUParticles3D


func _ready() -> void:
	_drops = _make_drops()
	add_child(_drops)
	_splashes = _make_splashes()
	add_child(_splashes)


func _process(_delta: float) -> void:
	var cam := get_viewport().get_camera_3d()
	if cam == null:
		return
	var p := cam.global_position
	# Lead the box a little in the camera's facing direction so the screen stays full.
	var fwd := -cam.global_transform.basis.z
	fwd.y = 0.0
	var lead := fwd.normalized() * extent * 0.45 if fwd.length() > 0.01 else Vector3.ZERO
	_drops.global_position = p + lead + Vector3.UP * height
	_splashes.global_position = Vector3(p.x + lead.x, p.y - 1.6, p.z + lead.z)
	_drops.amount_ratio = clampf(intensity, 0.0, 1.0)
	_splashes.amount_ratio = clampf(intensity, 0.0, 1.0)


func _make_drops() -> GPUParticles3D:
	var pm := ParticleProcessMaterial.new()
	pm.emission_shape = ParticleProcessMaterial.EMISSION_SHAPE_BOX
	pm.emission_box_extents = Vector3(extent, 1.0, extent)
	pm.direction = Vector3(0.08, -1.0, 0.03)
	pm.spread = 2.0
	pm.initial_velocity_min = 24.0
	pm.initial_velocity_max = 30.0
	pm.gravity = Vector3(0, -9.8, 0)
	pm.scale_min = 0.7
	pm.scale_max = 1.2

	var mat := StandardMaterial3D.new()
	mat.shading_mode = BaseMaterial3D.SHADING_MODE_UNSHADED
	mat.transparency = BaseMaterial3D.TRANSPARENCY_ALPHA
	mat.blend_mode = BaseMaterial3D.BLEND_MODE_ADD
	mat.billboard_mode = BaseMaterial3D.BILLBOARD_FIXED_Y
	mat.billboard_keep_scale = true
	mat.albedo_color = Color(0.62, 0.68, 0.78, 0.22)
	mat.albedo_texture = _streak_texture()
	mat.disable_receive_shadows = true

	var quad := QuadMesh.new()
	quad.size = Vector2(0.025, 0.9)
	quad.material = mat

	var p := GPUParticles3D.new()
	p.name = "RainDrops"
	p.amount = 9000
	p.lifetime = 0.9
	p.preprocess = 1.0
	p.local_coords = false
	p.process_material = pm
	p.draw_pass_1 = quad
	p.visibility_aabb = AABB(Vector3(-extent, -height - 6.0, -extent), Vector3(extent * 2.0, height + 8.0, extent * 2.0))
	p.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
	return p


func _make_splashes() -> GPUParticles3D:
	var pm := ParticleProcessMaterial.new()
	pm.emission_shape = ParticleProcessMaterial.EMISSION_SHAPE_BOX
	pm.emission_box_extents = Vector3(extent * 0.7, 0.05, extent * 0.7)
	pm.direction = Vector3.UP
	pm.spread = 35.0
	pm.initial_velocity_min = 0.6
	pm.initial_velocity_max = 1.4
	pm.gravity = Vector3(0, -9.8, 0)
	pm.scale_min = 0.5
	pm.scale_max = 1.0
	var fade := Curve.new()
	fade.add_point(Vector2(0.0, 1.0))
	fade.add_point(Vector2(1.0, 0.0))
	var fade_tex := CurveTexture.new()
	fade_tex.curve = fade
	pm.alpha_curve = fade_tex

	var mat := StandardMaterial3D.new()
	mat.shading_mode = BaseMaterial3D.SHADING_MODE_UNSHADED
	mat.transparency = BaseMaterial3D.TRANSPARENCY_ALPHA
	mat.blend_mode = BaseMaterial3D.BLEND_MODE_ADD
	mat.billboard_mode = BaseMaterial3D.BILLBOARD_ENABLED
	mat.vertex_color_use_as_albedo = true
	mat.albedo_color = Color(0.7, 0.75, 0.85, 0.12)
	mat.albedo_texture = _dot_texture()

	var quad := QuadMesh.new()
	quad.size = Vector2(0.05, 0.05)
	quad.material = mat

	var p := GPUParticles3D.new()
	p.name = "RainSplashes"
	p.amount = 1400
	p.lifetime = 0.25
	p.local_coords = false
	p.process_material = pm
	p.draw_pass_1 = quad
	p.cast_shadow = GeometryInstance3D.SHADOW_CASTING_SETTING_OFF
	return p


## Soft vertical streak: bright core fading to the edges and the tips.
static func _streak_texture() -> Texture2D:
	var img := Image.create(8, 64, false, Image.FORMAT_RGBA8)
	for y in 64:
		var v := 1.0 - absf(float(y) / 63.0 * 2.0 - 1.0)
		for x in 8:
			var u := 1.0 - absf(float(x) / 7.0 * 2.0 - 1.0)
			img.set_pixel(x, y, Color(1, 1, 1, clampf(u * u * v, 0.0, 1.0)))
	return ImageTexture.create_from_image(img)


## Soft round dot for splashes.
static func _dot_texture() -> Texture2D:
	var img := Image.create(16, 16, false, Image.FORMAT_RGBA8)
	for y in 16:
		for x in 16:
			var d := Vector2(x - 7.5, y - 7.5).length() / 7.5
			img.set_pixel(x, y, Color(1, 1, 1, clampf(1.0 - d, 0.0, 1.0)))
	return ImageTexture.create_from_image(img)
