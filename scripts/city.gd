extends Node3D
## Generates the city: road grid, sidewalk slabs and buildings.
##
## Facades and road markings are drawn by shaders rather than textures, so the
## whole city is a few hundred boxes and zero asset files. Swap _build_block()
## for real models when there are real models to swap in.

const BUILDING_SHADER := preload("res://shaders/building.gdshader")
const GROUND_SHADER := preload("res://shaders/ground.gdshader")

const BLOCK_SIZE := 46.0  ## one block, road included
const ROAD_WIDTH := 14.0  ## gap left between sidewalk slabs
const GRID := 13          ## GRID x GRID blocks (odd keeps the spawn roads in place)
const SIDEWALK_HEIGHT := 0.16

## Concrete / brick / glass-tower facade tones.
const FACADE_TONES: Array[Color] = [
	Color(0.52, 0.50, 0.47),
	Color(0.44, 0.41, 0.39),
	Color(0.58, 0.46, 0.38),
	Color(0.36, 0.38, 0.42),
	Color(0.62, 0.60, 0.55),
	Color(0.30, 0.33, 0.36),
]

## CC0 photo facades (ambientCG). Lit = has a window emission map.
const FACADES := [
	{"name": "Facade009", "lit": true, "tile": Vector2(14.0, 14.0), "tower": true},
	{"name": "Facade017", "lit": true, "tile": Vector2(16.0, 16.0), "tower": true},
	{"name": "Facade018A", "lit": true, "tile": Vector2(10.0, 10.0), "tower": false},
	{"name": "Facade001", "lit": false, "tile": Vector2(9.0, 9.0), "tower": false},
	{"name": "Facade006", "lit": false, "tile": Vector2(9.0, 9.0), "tower": false},
]
const TEX_DIR := "res://assets/textures/ambientcg/"

var _rng := RandomNumberGenerator.new()
var _facade_tex: Array = []
var _concrete: Texture2D


func _ready() -> void:
	# Fixed seed so the city is the same every run while we're tuning.
	_rng.seed = 20260809
	_concrete = load(TEX_DIR + "Concrete049_Color.jpg")
	for f in FACADES:
		_facade_tex.append({
			"colour": load(TEX_DIR + f.name + "_Color.jpg"),
			"normal": load(TEX_DIR + f.name + "_NormalGL.jpg"),
			"emission": load(TEX_DIR + f.name + "_Emission.jpg") if f.lit else null,
		})
	_build_ground()
	_build_boundary()
	for gx in GRID:
		for gz in GRID:
			_build_block(gx, gz)


## Walls around the map edge. Without these you can simply drive off the world
## and fall forever, which is exactly what happened the first time it was tested.
func _build_boundary() -> void:
	var extent := float(GRID) * BLOCK_SIZE
	var half := extent * 0.5
	var wall_height := 4.0
	var thickness := 2.0
	var mat := _plain_material(Color(0.30, 0.30, 0.32), 0.9)

	for i in 4:
		var along_x := i < 2
		var sign := 1.0 if i % 2 == 0 else -1.0
		var pos := Vector3(0.0, wall_height * 0.5, sign * half)
		var size := Vector3(extent + thickness * 2.0, wall_height, thickness)
		if not along_x:
			pos = Vector3(sign * half, wall_height * 0.5, 0.0)
			size = Vector3(thickness, wall_height, extent + thickness * 2.0)
		_add_box(pos, size, mat)


func _build_ground() -> void:
	var extent := float(GRID) * BLOCK_SIZE
	var body := StaticBody3D.new()
	body.name = "Ground"

	var mat := ShaderMaterial.new()
	mat.shader = GROUND_SHADER
	mat.set_shader_parameter("block_size", BLOCK_SIZE)
	mat.set_shader_parameter("world_extent", extent)
	mat.set_shader_parameter("asphalt_tex", load(TEX_DIR + "Asphalt031_Color.jpg"))
	mat.set_shader_parameter("asphalt_normal", load(TEX_DIR + "Asphalt031_NormalGL.jpg"))

	var mesh := MeshInstance3D.new()
	var plane := PlaneMesh.new()
	plane.size = Vector2(extent, extent)
	# More subdivisions keeps the shader's world-space maths well behaved.
	plane.subdivide_width = 8
	plane.subdivide_depth = 8
	mesh.mesh = plane
	mesh.material_override = mat
	body.add_child(mesh)

	# Collision sits just under the visible plane so the top face is exactly y=0.
	var col := CollisionShape3D.new()
	var shape := BoxShape3D.new()
	shape.size = Vector3(extent, 1.0, extent)
	col.shape = shape
	col.position = Vector3(0.0, -0.5, 0.0)
	body.add_child(col)

	add_child(body)


func _build_block(gx: int, gz: int) -> void:
	var extent := float(GRID) * BLOCK_SIZE
	var centre := Vector3(
		-extent * 0.5 + gx * BLOCK_SIZE + BLOCK_SIZE * 0.5,
		0.0,
		-extent * 0.5 + gz * BLOCK_SIZE + BLOCK_SIZE * 0.5)

	var inner := BLOCK_SIZE - ROAD_WIDTH

	_add_box(
		centre + Vector3(0.0, SIDEWALK_HEIGHT * 0.5, 0.0),
		Vector3(inner, SIDEWALK_HEIGHT, inner),
		_sidewalk_material())

	# Downtown sits in the middle of the map, so towers get taller toward it.
	var from_centre := Vector2(gx - (GRID - 1) * 0.5, gz - (GRID - 1) * 0.5).length()
	var downtown := clampf(1.0 - from_centre / (GRID * 0.6), 0.0, 1.0)

	var pad := 2.0
	var cell := (inner - pad * 3.0) * 0.5
	for bx in 2:
		for bz in 2:
			if _rng.randf() < 0.12:
				continue  # leave the occasional empty lot

			var base_height := _rng.randf_range(10.0, 30.0)
			var height := base_height + downtown * _rng.randf_range(20.0, 70.0)
			var w := cell * _rng.randf_range(0.74, 0.95)
			var d := cell * _rng.randf_range(0.74, 0.95)
			var px := centre.x - inner * 0.5 + pad + cell * 0.5 + bx * (cell + pad)
			var pz := centre.z - inner * 0.5 + pad + cell * 0.5 + bz * (cell + pad)

			_add_box(
				Vector3(px, SIDEWALK_HEIGHT + height * 0.5, pz),
				Vector3(w, height, d),
				_facade_material(height, downtown))


## Downtown gets glass and office towers, the outer districts old brick and plaster.
func _facade_material(height: float, downtown: float) -> ShaderMaterial:
	var pool: Array[int] = []
	for i in FACADES.size():
		var tower: bool = FACADES[i].tower
		if (downtown > 0.45 and height > 35.0) == tower or _rng.randf() < 0.15:
			pool.append(i)
	if pool.is_empty():
		pool.append(_rng.randi() % FACADES.size())
	var idx: int = pool[_rng.randi() % pool.size()]
	var f: Dictionary = FACADES[idx]
	var t: Dictionary = _facade_tex[idx]
	var mat := ShaderMaterial.new()
	mat.shader = BUILDING_SHADER
	mat.set_shader_parameter("facade_colour", t.colour)
	mat.set_shader_parameter("facade_normal", t.normal)
	mat.set_shader_parameter("has_emission", t.emission != null)
	if t.emission != null:
		mat.set_shader_parameter("facade_emission", t.emission)
	mat.set_shader_parameter("roof_colour_tex", _concrete)
	mat.set_shader_parameter("tile_metres", f.tile)
	var tone: Color = FACADE_TONES[_rng.randi() % FACADE_TONES.size()]
	mat.set_shader_parameter("tint", Color(1, 1, 1).lerp(tone * 1.6, 0.25))
	mat.set_shader_parameter("window_glow", [Color(1.0, 0.85, 0.6), Color(0.7, 1.0, 0.8), Color(0.8, 0.95, 1.0)][_rng.randi() % 3])
	mat.set_shader_parameter("lit_ratio", _rng.randf_range(0.2, 0.55))
	mat.set_shader_parameter("building_height", height)
	mat.set_shader_parameter("seed", _rng.randf() * 50.0)
	return mat


## Wet concrete pavement.
func _sidewalk_material() -> StandardMaterial3D:
	var mat := StandardMaterial3D.new()
	mat.albedo_texture = _concrete
	mat.albedo_color = Color(0.5, 0.5, 0.52)
	mat.uv1_triplanar = true
	mat.uv1_world_triplanar = true
	mat.uv1_scale = Vector3(0.25, 0.25, 0.25)
	mat.roughness = 0.4
	mat.clearcoat_enabled = true
	mat.clearcoat = 0.8
	mat.clearcoat_roughness = 0.08
	return mat


func _add_box(pos: Vector3, size: Vector3, material: Material) -> void:
	var body := StaticBody3D.new()
	body.position = pos

	var mesh := MeshInstance3D.new()
	var box := BoxMesh.new()
	box.size = size
	mesh.mesh = box
	mesh.material_override = material
	body.add_child(mesh)

	var col := CollisionShape3D.new()
	var shape := BoxShape3D.new()
	shape.size = size
	col.shape = shape
	body.add_child(col)

	add_child(body)


func _plain_material(colour: Color, roughness: float) -> StandardMaterial3D:
	var mat := StandardMaterial3D.new()
	mat.albedo_color = colour
	mat.roughness = roughness
	return mat
