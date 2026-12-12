extends CanvasLayer
## Title screen and pause menu in a worn mid-2000s style: graffiti title, typewriter
## menu, grunge overlay, wall tags and falling green code in the background.
## The game world keeps rendering (paused) behind it. Esc opens / closes the pause menu.

const GREEN := Color("39ff7a")
const PALE := Color("b8ffd0")
const TAGS := ["WAKE UP", "SYSTEM", "EXIT", "NO EXIT", "FOLLOW", "GLITCH", "OPERATOR", "404", "DEJA VU", "RUN"]
const TAG_COLORS := [Color("39ff7a"), Color("b8ffd0"), Color("e9e9e9"), Color("1f9e4a"), Color("ff3b3b")]

var _root: Control
var _title_box: VBoxContainer
var _pause_box: VBoxContainer
var _help: Label
var _started := false


func _ready() -> void:
	layer = 50
	process_mode = Node.PROCESS_MODE_ALWAYS
	_build()
	_show_title()
	# Dev check: `-- --autoshot=<path> [--menu]` saves one frame and quits.
	for arg in OS.get_cmdline_user_args():
		if arg.begins_with("--autoshot="):
			_autoshot(arg.trim_prefix("--autoshot="), "--menu" in OS.get_cmdline_user_args())


func _autoshot(path: String, keep_menu: bool) -> void:
	if not keep_menu:
		_start()
	for i in 90:
		await get_tree().process_frame
	get_viewport().get_texture().get_image().save_png(path)
	get_tree().quit()


func _input(event: InputEvent) -> void:
	if not (event is InputEventKey and event.pressed and not event.echo and event.keycode == KEY_ESCAPE):
		return
	get_viewport().set_input_as_handled()
	if not _started:
		return
	if _root.visible:
		_resume()
	else:
		_show_pause()


func _build() -> void:
	_root = Control.new()
	_root.set_anchors_preset(Control.PRESET_FULL_RECT)
	_root.mouse_filter = Control.MOUSE_FILTER_STOP
	add_child(_root)

	_root.add_child(GraffitiStyle.grunge_overlay(Color(0.62, 1.0, 0.74)))
	_root.add_child(_CodeRain.new())
	_root.add_child(GraffitiStyle.tag_layer(TAGS, TAG_COLORS, 1999))

	var center := CenterContainer.new()
	center.set_anchors_preset(Control.PRESET_FULL_RECT)
	_root.add_child(center)
	var col := VBoxContainer.new()
	col.alignment = BoxContainer.ALIGNMENT_CENTER
	col.add_theme_constant_override("separation", 14)
	center.add_child(col)

	col.add_child(GraffitiStyle.title("DARK CITY ONLINE", 104, [GREEN, PALE, Color("e9e9e9")]))
	var sub := Label.new()
	sub.text = "> the city is a program. you are awake."
	sub.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
	sub.add_theme_font_override("font", GraffitiStyle.font(GraffitiStyle.MONO_FONT))
	sub.add_theme_font_size_override("font_size", 24)
	sub.add_theme_color_override("font_color", GREEN)
	col.add_child(sub)

	_title_box = VBoxContainer.new()
	_title_box.add_theme_constant_override("separation", 6)
	col.add_child(_title_box)
	_add_button(_title_box, "JACK IN", _start)
	_add_button(_title_box, "CONTROLS", _toggle_help)
	_add_button(_title_box, "QUIT", func() -> void: get_tree().quit())

	_pause_box = VBoxContainer.new()
	_pause_box.add_theme_constant_override("separation", 6)
	col.add_child(_pause_box)
	_add_button(_pause_box, "RESUME", _resume)
	_add_button(_pause_box, "CONTROLS", _toggle_help)
	_add_button(_pause_box, "QUIT", func() -> void: get_tree().quit())

	_help = Label.new()
	_help.text = "WASD move   SHIFT run   SPACE jump   MOUSE look   CLICK punch\nE enter / leave car   ESC pause"
	_help.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
	_help.add_theme_font_override("font", GraffitiStyle.font(GraffitiStyle.MONO_FONT))
	_help.add_theme_font_size_override("font_size", 20)
	_help.add_theme_color_override("font_color", PALE)
	_help.visible = false
	col.add_child(_help)


func _add_button(box: VBoxContainer, text: String, action: Callable) -> void:
	var b := GraffitiStyle.button(text, GREEN)
	b.pressed.connect(action)
	box.add_child(b)


func _show_title() -> void:
	get_tree().paused = true
	_root.visible = true
	_title_box.visible = true
	_pause_box.visible = false
	Input.mouse_mode = Input.MOUSE_MODE_VISIBLE
	(_title_box.get_child(0) as Control).grab_focus.call_deferred()


func _show_pause() -> void:
	get_tree().paused = true
	_root.visible = true
	_title_box.visible = false
	_pause_box.visible = true
	_help.visible = false
	Input.mouse_mode = Input.MOUSE_MODE_VISIBLE
	(_pause_box.get_child(0) as Control).grab_focus.call_deferred()


func _start() -> void:
	_started = true
	GraffitiStyle.flash(self)
	_resume()


func _resume() -> void:
	_root.visible = false
	_help.visible = false
	get_tree().paused = false
	Input.mouse_mode = Input.MOUSE_MODE_CAPTURED


func _toggle_help() -> void:
	_help.visible = not _help.visible


## Columns of falling green glyphs behind the menu.
class _CodeRain extends Control:
	const GLYPHS := "0123456789ABCDEFGHJKLMNPRSTUVXZ+-*=<>#$%&@"
	var _font: Font
	var _cols: Array = []
	var _rng := RandomNumberGenerator.new()

	func _ready() -> void:
		set_anchors_preset(Control.PRESET_FULL_RECT)
		mouse_filter = Control.MOUSE_FILTER_IGNORE
		_font = GraffitiStyle.font(GraffitiStyle.MONO_FONT)
		_rng.seed = 7

	func _process(delta: float) -> void:
		var step := 22.0
		var n := int(size.x / step) + 1
		while _cols.size() < n:
			_cols.append({"y": _rng.randf_range(-size.y, 0.0), "speed": _rng.randf_range(80.0, 260.0), "len": _rng.randi_range(6, 22)})
		for c in _cols:
			c.y += c.speed * delta
			if c.y - c.len * step > size.y:
				c.y = _rng.randf_range(-200.0, 0.0)
				c.speed = _rng.randf_range(80.0, 260.0)
		queue_redraw()

	func _draw() -> void:
		var step := 22.0
		for i in _cols.size():
			var c: Dictionary = _cols[i]
			for k in int(c.len):
				var y: float = c.y - k * step
				if y < -step or y > size.y + step:
					continue
				var a := (1.0 - float(k) / float(c.len)) * 0.55
				var col := Color(0.85, 1.0, 0.88, a * 1.6) if k == 0 else Color(0.2, 1.0, 0.45, a)
				var g := GLYPHS[(i * 7 + k * 13 + int(c.y / step)) % GLYPHS.length()]
				draw_string(_font, Vector2(i * step, y), g, HORIZONTAL_ALIGNMENT_LEFT, -1, 18, col)
