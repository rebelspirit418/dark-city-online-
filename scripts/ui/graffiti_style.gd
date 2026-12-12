class_name GraffitiStyle
extends RefCounted
## Mid-2000s street menu look shared by the menus: spray-paint title font, worn
## typewriter menu font, a grunge screen overlay (desaturated, grain, scratches,
## vignette, flicker) and scattered wall tags.

const TITLE_FONT := "res://assets/fonts/SedgwickAveDisplay-Regular.ttf"
const DRIP_FONT := "res://assets/fonts/RubikWetPaint-Regular.ttf"
const MARKER_FONT := "res://assets/fonts/PermanentMarker-Regular.ttf"
const MENU_FONT := "res://assets/fonts/SpecialElite-Regular.ttf"
const MONO_FONT := "res://assets/fonts/ShareTechMono-Regular.ttf"

const GRUNGE_SHADER := """
shader_type canvas_item;
uniform sampler2D screen_tex : hint_screen_texture, filter_linear_mipmap;
uniform vec3 tint = vec3(1.0, 0.86, 0.66);
uniform float desaturate = 0.72;
uniform float darken = 0.62;
uniform float grain = 0.09;
uniform float vignette = 1.25;
float hash(vec2 p) { return fract(sin(dot(p, vec2(127.1, 311.7))) * 43758.5453); }
void fragment() {
	vec3 c = textureLod(screen_tex, SCREEN_UV, 0.0).rgb;
	float l = dot(c, vec3(0.299, 0.587, 0.114));
	c = mix(c, vec3(l), desaturate) * tint * darken;
	float t = floor(TIME * 18.0);
	c += (hash(UV * 900.0 + t) - 0.5) * grain;
	float sx = floor(UV.x * 240.0 + t * 7.0);
	float scratch = step(0.996, hash(vec2(sx, t))) * step(hash(vec2(sx, 3.0)), 0.8);
	c += scratch * 0.18;
	vec2 d = UV - 0.5;
	c *= clamp(1.0 - dot(d, d) * vignette * 2.0, 0.0, 1.0);
	c *= 0.96 + 0.04 * hash(vec2(t, 1.0));
	c *= 0.94 + 0.06 * sin(SCREEN_UV.y * 900.0);
	COLOR = vec4(c, 1.0);
}
"""

const TAG_WORDS := ["NIGHT", "NO RULES", "RUN", "414", "STREET", "HEAT", "OUTRUN", "KING", "TAG", "CREW"]
const TAG_COLORS := [Color("ff5a1f"), Color("ffd23f"), Color("e9e9e9"), Color("39c6ff"), Color("ff3e8a"), Color("8cff5a")]


static func font(path: String) -> Font:
	var f := load(path) as Font
	return f if f != null else ThemeDB.fallback_font


## Full-screen grunge overlay: put it above the menu background, below the buttons.
static func grunge_overlay(tint := Color(1.0, 0.86, 0.66)) -> ColorRect:
	var sh := Shader.new()
	sh.code = GRUNGE_SHADER
	var mat := ShaderMaterial.new()
	mat.shader = sh
	mat.set_shader_parameter("tint", Vector3(tint.r, tint.g, tint.b))
	var r := ColorRect.new()
	r.name = "Grunge"
	r.set_anchors_preset(Control.PRESET_FULL_RECT)
	r.mouse_filter = Control.MOUSE_FILTER_IGNORE
	r.material = mat
	return r


## Scattered spray tags across the screen edges (seeded, so they stay put).
static func tag_layer(words: Array = TAG_WORDS, colors: Array = TAG_COLORS, seed_value := 2006) -> Control:
	var layer := Control.new()
	layer.name = "Tags"
	layer.set_anchors_preset(Control.PRESET_FULL_RECT)
	layer.mouse_filter = Control.MOUSE_FILTER_IGNORE
	var rng := RandomNumberGenerator.new()
	rng.seed = seed_value
	var fonts := [font(TITLE_FONT), font(MARKER_FONT), font(DRIP_FONT)]
	for i in 14:
		var l := Label.new()
		l.text = String(words[rng.randi_range(0, words.size() - 1)])
		l.add_theme_font_override("font", fonts[rng.randi_range(0, fonts.size() - 1)])
		l.add_theme_font_size_override("font_size", rng.randi_range(34, 96))
		var c: Color = colors[rng.randi_range(0, colors.size() - 1)]
		c.a = rng.randf_range(0.12, 0.26)
		l.add_theme_color_override("font_color", c)
		l.add_theme_color_override("font_outline_color", Color(0, 0, 0, c.a))
		l.add_theme_constant_override("outline_size", 6)
		l.rotation_degrees = rng.randf_range(-16.0, 12.0)
		# Keep tags on the left and right thirds so the menu stays readable.
		var side := 0.01 + rng.randf() * 0.12 if i % 2 == 0 else 0.78 + rng.randf() * 0.14
		l.anchor_left = side
		l.anchor_right = side
		l.anchor_top = rng.randf_range(0.04, 0.9)
		l.anchor_bottom = l.anchor_top
		l.mouse_filter = Control.MOUSE_FILTER_IGNORE
		layer.add_child(l)
	return layer


## Big spray-paint title with a hard drop shadow, slightly rotated.
static func title(text: String, size := 110, colors: Array = [Color("ff5a1f"), Color("ffd23f"), Color("f2f2f2")]) -> RichTextLabel:
	var t := RichTextLabel.new()
	t.name = "GraffitiTitle"
	t.bbcode_enabled = true
	t.fit_content = true
	t.scroll_active = false
	t.autowrap_mode = TextServer.AUTOWRAP_OFF
	t.custom_minimum_size = Vector2(900, size * 1.35)
	t.horizontal_alignment = HORIZONTAL_ALIGNMENT_CENTER
	t.rotation_degrees = -2.5
	var bb := "[center]"
	var ci := 0
	for i in text.length():
		var ch := text.substr(i, 1)
		if ch == " ":
			bb += ch
			continue
		bb += "[color=#%s]%s[/color]" % [(colors[ci % colors.size()] as Color).to_html(false), ch]
		ci += 1
	t.text = bb + "[/center]"
	t.add_theme_font_override("normal_font", font(TITLE_FONT))
	t.add_theme_font_size_override("normal_font_size", size)
	t.add_theme_color_override("font_outline_color", Color("0d0b0a"))
	t.add_theme_constant_override("outline_size", 14)
	t.add_theme_color_override("font_shadow_color", Color(0, 0, 0, 0.9))
	t.add_theme_constant_override("shadow_offset_x", 8)
	t.add_theme_constant_override("shadow_offset_y", 9)
	t.mouse_filter = Control.MOUSE_FILTER_IGNORE
	return t


## Worn menu button: no box, typewriter letters, spray-orange on hover/focus with a slight shake.
static func button(text: String, accent := Color("ff5a1f")) -> Button:
	var b := Button.new()
	b.text = text
	b.flat = true
	b.alignment = HORIZONTAL_ALIGNMENT_LEFT
	b.custom_minimum_size = Vector2(380, 54)
	b.size_flags_horizontal = Control.SIZE_SHRINK_CENTER
	b.add_theme_font_override("font", font(MENU_FONT))
	b.add_theme_font_size_override("font_size", 34)
	b.add_theme_color_override("font_color", Color(0.86, 0.84, 0.8))
	b.add_theme_color_override("font_hover_color", accent)
	b.add_theme_color_override("font_focus_color", accent)
	b.add_theme_color_override("font_pressed_color", Color.WHITE)
	b.add_theme_color_override("font_outline_color", Color(0, 0, 0, 0.9))
	b.add_theme_constant_override("outline_size", 6)
	var empty := StyleBoxEmpty.new()
	for s in ["normal", "hover", "pressed", "focus", "disabled"]:
		b.add_theme_stylebox_override(s, empty)
	var hi := StyleBoxFlat.new()
	hi.bg_color = Color(accent.r, accent.g, accent.b, 0.16)
	hi.border_color = accent
	hi.border_width_left = 6
	hi.skew = Vector2(-0.18, 0.0)
	hi.content_margin_left = 18.0
	b.add_theme_stylebox_override("hover", hi)
	b.add_theme_stylebox_override("focus", hi)
	b.mouse_entered.connect(func() -> void: _jolt(b))
	b.focus_entered.connect(func() -> void: _jolt(b))
	return b


static func _jolt(b: Button) -> void:
	if not b.is_inside_tree():
		return
	var tw := b.create_tween()
	b.pivot_offset = b.size * 0.5
	tw.tween_property(b, "rotation_degrees", -1.6, 0.04)
	tw.tween_property(b, "rotation_degrees", 1.0, 0.05)
	tw.tween_property(b, "rotation_degrees", 0.0, 0.06)


## Quick 2000s flash transition on top of everything.
static func flash(host: Node) -> void:
	var layer := CanvasLayer.new()
	layer.layer = 120
	host.get_tree().root.add_child(layer)
	var r := ColorRect.new()
	r.set_anchors_preset(Control.PRESET_FULL_RECT)
	r.color = Color(1, 1, 1, 0.9)
	r.mouse_filter = Control.MOUSE_FILTER_IGNORE
	layer.add_child(r)
	var tw := r.create_tween()
	tw.tween_property(r, "color", Color(1, 0.75, 0.45, 0.0), 0.45)
	tw.tween_callback(layer.queue_free)
