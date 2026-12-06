extends Control

const Concepts = preload("res://concepts.gd")
const P8Batch = preload("res://p8_batch.gd")
const P11Catalog = preload("res://p11_catalog.gd")
const RigCorrections = preload("res://rig_corrections.gd")
const CandidateInbox = preload("res://candidate_inbox.gd")
const CandidateSubmit = preload("res://candidate_submit.gd")
var submit_dialog: CandidateSubmit
var pilot_mode := false
var pilot_toggle: Button
var candidate_mode := false
var candidate_toggle: Button
var rig_correction_mode := false
var correction_toggle: Button
var p11_mode := true
var p11_rows: Array = []
var p11_status := "No validated P11 assets installed"
var p8_start := -1
var p8_rows: Array = []
var active_p8 := false
var p8_status := "P8 batch not installed"
var p8_previous: Button
var p8_next: Button
var p10_start := -1
var p10_rows: Array = []
var active_p10 := false
var p10_status := "P10 batch not installed"
const MODEL_DIR = "user://models"
const REPORT_DIR = "user://reports"
const MAX_GLB_BYTES = 32 * 1024 * 1024
var family: OptionButton
var style: OptionButton
var compare_style: OptionButton
var technology: OptionButton
var lod: OptionButton
var camera_angle: OptionButton
var source: OptionButton
var speed: OptionButton
var clip: OptionButton
var action: OptionButton
var lighting: OptionButton
var animation_hint: Label
var search_box: LineEdit
var family_ids: Array[int] = []
var stress: OptionButton
var comparison: CheckButton
var shadow: CheckButton
var ground: CheckButton
var orbit: CheckButton
var info: Label
var status: Label
var caption_a: Label
var caption_b: Label
var view_a: Dictionary
var view_b: Dictionary
var pane_b: VBoxContainer
var local_paths: Array[String] = []
var catalog_count := 0
var catalog_status := "Generated catalog not installed"
var catalog_revision := ""
var compare_previous: CheckButton
var previous_reference_paths: Array[String] = []
var evolution_start := -1
var evolution_count := 0
var evolution_status := "REF-05 not installed"
var active_evolution := false
const EVOLUTION_KINDS = ["tower-mechanical","tower-industrial","lumber-mechanical","lumber-industrial"]
var environment_start := -1
var environment_count := 0
var environment_status := "REF-04 not installed"
var active_environment := false
var active_mixed := false
var mixed_index := -1
const ENV_KINDS = ["scout","grass","path","vegetation","rock","wood","stone","copper","iron"]
var projectile_start := -1
var projectile_count := 0
var projectile_status := "P5 projectiles not installed"
var active_projectile := false
var collectible_start := -1
var collectible_count := 0
var collectible_status := "P5 collectibles not installed"
var active_collectible := false
var biome_start := -1
var biome_count := 0
var biome_status := "P4 environment not installed"
var active_biome := false
var infrastructure_start := -1
var infrastructure_count := 0
var infrastructure_status := "P4 infrastructure not installed"
var active_infrastructure := false
var civilization_start := -1
var civilization_count := 0
var civilization_status := "P4 civilization not installed"
var active_civilization := false
var active_civilization_hq := false
var boss_start := -1
var boss_count := 0
var boss_status := "P3 bosses not installed"
var active_boss := false
var air_enemy_start := -1
var air_enemy_count := 0
var air_enemy_status := "P3 air enemies not installed"
var active_air_enemy := false
var ground_enemy_start := -1
var ground_enemy_count := 0
var ground_enemy_status := "P3 ground enemies not installed"
var active_ground_enemy := false
var tower_expansion_start := -1
var tower_expansion_count := 0
var tower_expansion_status := "P2 towers not installed"
var active_tower_expansion := false
var deposit_start := -1
var deposit_count := 0
var deposit_status := "P1 deposits not installed"
var active_deposit := false
var settlement_expansion_start := -1
var settlement_expansion_count := 0
var settlement_expansion_status := "P1 settlement not installed"
var active_settlement_expansion := false
var playtest_start := -1
var playtest_count := 0
var playtest_status := "P0 world not installed"
var active_playtest := false
var combat_start := -1
var combat_count := 0
var combat_status := "P0 combat not installed"
var active_combat := false
var civic_start := -1
var civic_count := 0
var civic_status := "A04 civic not installed"
var active_civic := false
var landmark_start := -1
var landmark_count := 0
var active_landmark := false
var landmark_status := "REF-03 not installed"
var extraction_start := -1
var extraction_count := 0
var active_extraction := false
var extraction_status := "REF-02 not installed"
var reference_count := 0
var reference_revision := ""
var reference_start := -1
var active_reference := false
var reference_status := "REF-01 not installed"
var zoom := 6.5
var yaw := 15.0
var elevation := 60.0
var time := 0.0
var elapsed := 0.0
var imported := false
var error_text := ""
var rebuilding := false
var busy := false

func _ready() -> void:
	Engine.max_fps = 60
	p11_mode = not ("--legacy-catalog" in OS.get_cmdline_user_args() or "--studio-smoke" in OS.get_cmdline_user_args())
	rig_correction_mode = "--studio-rig-smoke" in OS.get_cmdline_user_args()
	candidate_mode = "--studio-candidate-smoke" in OS.get_cmdline_user_args()
	pilot_mode = "--studio-pilot-smoke" in OS.get_cmdline_user_args()
	DirAccess.make_dir_recursive_absolute(ProjectSettings.globalize_path(MODEL_DIR))
	DirAccess.make_dir_recursive_absolute(ProjectSettings.globalize_path(REPORT_DIR))
	var theme_local := Theme.new()
	theme_local.default_font_size = 16
	theme = theme_local
	var bg := ColorRect.new()
	bg.color = Color("17222b")
	bg.set_anchors_and_offsets_preset(Control.PRESET_FULL_RECT)
	bg.mouse_filter = Control.MOUSE_FILTER_IGNORE
	add_child(bg)
	var outer := MarginContainer.new()
	outer.set_anchors_and_offsets_preset(Control.PRESET_FULL_RECT)
	for edge in ["left","right","top","bottom"]:
		outer.add_theme_constant_override("margin_"+edge, 14)
	add_child(outer)
	var stack := VBoxContainer.new()
	stack.add_theme_constant_override("separation", 10)
	outer.add_child(stack)
	var header := HBoxContainer.new()
	stack.add_child(header)
	var title := _label(header,"THE TOWER  /  ASSET STUDIO v0.44")
	title.add_theme_font_size_override("font_size",26)
	title.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	_button(header,"Reset camera",_reset_camera)
	_button(header,"Export report",_export_report)
	var performance := _button(header,"Performance lab",func(): get_tree().change_scene_to_file("res://Performance.tscn"))
	performance.visible = not p11_mode
	_button(header,"Quit",func(): get_tree().quit())
	var main := HBoxContainer.new()
	main.size_flags_vertical = Control.SIZE_EXPAND_FILL
	main.add_theme_constant_override("separation",12)
	stack.add_child(main)
	var left_scroll := ScrollContainer.new()
	left_scroll.custom_minimum_size.x = 250
	left_scroll.horizontal_scroll_mode = ScrollContainer.SCROLL_MODE_DISABLED
	left_scroll.follow_focus = true
	main.add_child(left_scroll)
	var left := VBoxContainer.new()
	left.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	left_scroll.add_child(left)
	_label(left,"P11 / NEW ART" if p11_mode else "ARCHIVE / LEGACY CATALOG")
	source = _option(left,"Source",["Built-in concepts"])
	_button(left,"Refresh models",_refresh_files)
	correction_toggle = _button(left,"Rig corrections",_toggle_rig_corrections)
	correction_toggle.visible = p11_mode
	candidate_toggle = _button(left,"Candidate inbox",_toggle_candidate_inbox)
	candidate_toggle.visible = p11_mode
	pilot_toggle = _button(left,"Technical pilot",_toggle_pilot)
	pilot_toggle.visible = false
	var submit_button := _button(left,"Submit candidate…",_open_candidate_submission)
	submit_button.visible = p11_mode
	submit_dialog = CandidateSubmit.new()
	add_child(submit_dialog)
	submit_dialog.submitted.connect(func():
		candidate_mode=true
		pilot_mode=false
		rig_correction_mode=false
		_refresh_files())
	var batch_nav := HBoxContainer.new()
	left.add_child(batch_nav)
	p8_previous = _button(batch_nav,"Batch previous",func(): _step_p8(-1))
	p8_next = _button(batch_nav,"Batch next",func(): _step_p8(1))
	var legacy_controls := VBoxContainer.new()
	left.add_child(legacy_controls)
	legacy_controls.visible = not p11_mode
	search_box = LineEdit.new()
	search_box.placeholder_text = "Filter asset families"
	legacy_controls.add_child(search_box)
	family = _option(legacy_controls,"Asset family",Concepts.FAMILIES)
	for i in range(Concepts.FAMILIES.size()):
		family_ids.append(i)
	search_box.text_changed.connect(_filter_families)
	style = _option(legacy_controls,"Style A / primary",Concepts.STYLES)
	technology = _option(legacy_controls,"Technology vocabulary",Concepts.TECH)
	lod = _option(legacy_controls,"Geometry detail",["LOD 0 · full","LOD 1 · reduced","LOD 2 · simplified"])
	comparison = _check(legacy_controls,"Compare variants",false)
	compare_previous = _check(legacy_controls,"Compare with original V1",false)
	compare_style = _option(legacy_controls,"Style B / comparison",Concepts.STYLES,1)
	stress = _option(legacy_controls,"Visual stress scene",["Single model","25 concepts","100 concepts"])
	var center := HBoxContainer.new()
	center.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	center.size_flags_vertical = Control.SIZE_EXPAND_FILL
	main.add_child(center)
	var pane_a := VBoxContainer.new()
	pane_a.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	center.add_child(pane_a)
	caption_a = _label(pane_a,"PRIMARY")
	view_a = _make_view(pane_a)
	pane_b = VBoxContainer.new()
	pane_b.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	center.add_child(pane_b)
	caption_b = _label(pane_b,"COMPARISON")
	view_b = _make_view(pane_b)
	var right_scroll := ScrollContainer.new()
	right_scroll.custom_minimum_size.x = 245
	right_scroll.horizontal_scroll_mode = ScrollContainer.SCROLL_MODE_DISABLED
	right_scroll.follow_focus = true
	main.add_child(right_scroll)
	var right := VBoxContainer.new()
	right.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	right_scroll.add_child(right)
	_label(right,"INSPECTOR")
	camera_angle = _option(right,"Camera elevation",["50 degrees","60 degrees","70 degrees"],1)
	orbit = _check(right,"Allow viewport drag",false)
	lighting = _option(right,"Lighting",["Neutral daylight","Soft studio","Dusk"])
	shadow = _check(right,"Shadows",true)
	ground = _check(right,"Ground plane",true)
	_label(right,"Zoom")
	var zoom_row := HBoxContainer.new()
	right.add_child(zoom_row)
	_button(zoom_row,"−",func(): _set_zoom(zoom * 1.2))
	_button(zoom_row,"+",func(): _set_zoom(zoom / 1.2))
	_button(zoom_row,"Fit",_fit_model)
	var rotate_row := HBoxContainer.new()
	right.add_child(rotate_row)
	_button(rotate_row,"Rotate L",func(): _rotate(-15.0))
	_button(rotate_row,"Rotate R",func(): _rotate(15.0))
	var legacy_action := VBoxContainer.new()
	right.add_child(legacy_action)
	legacy_action.visible = not p11_mode
	action = _option(legacy_action,"Action",["Idle"])
	var action_row := HBoxContainer.new()
	right.add_child(action_row)
	_button(action_row,"Replay",_replay_action)
	_button(action_row,"Pause / play",_toggle_pause)
	animation_hint = _label(right,"")
	animation_hint.autowrap_mode = TextServer.AUTOWRAP_WORD_SMART
	speed = _option(right,"Animation speed",["Paused","1x","2x","4x"],1)
	clip = _option(right,"Imported animation",["None"])
	info = _label(right,"")
	info.autowrap_mode = TextServer.AUTOWRAP_WORD_SMART
	info.size_flags_vertical = Control.SIZE_EXPAND_FILL
	_button(right,"Save screenshot",_screenshot)
	status = _label(stack,"")
	status.autowrap_mode = TextServer.AUTOWRAP_WORD_SMART
	_label(stack,"Menus: D-pad / arrows + A / Enter or pointer / triggers. Camera: dedicated buttons or wheel over preview.")
	for opt in [source,family,style,compare_style,technology,lod,stress]:
		opt.item_selected.connect(func(_index): _rebuild())
	comparison.toggled.connect(func(_on): _rebuild())
	compare_previous.toggled.connect(func(on):
		if on:
			comparison.set_pressed_no_signal(true)
		_rebuild())
	camera_angle.item_selected.connect(func(index):
		elevation = 50.0 + index*10.0
		_update_cameras())
	orbit.toggled.connect(func(_on): _update_cameras())
	lighting.item_selected.connect(func(_index): _update_cameras())
	action.item_selected.connect(func(_index): _replay_action())
	shadow.toggled.connect(func(_on): _update_cameras())
	ground.toggled.connect(func(_on): _update_cameras())
	speed.item_selected.connect(func(_index): _apply_clips())
	clip.item_selected.connect(func(_index): _apply_clips())
	_refresh_files()
	if p11_mode:
		source.grab_focus()
	else:
		family.grab_focus()
	if "--studio-submit-smoke" in OS.get_cmdline_user_args():
		call_deferred("_submit_smoke")
	elif "--studio-p11-smoke" in OS.get_cmdline_user_args() or "--studio-rig-smoke" in OS.get_cmdline_user_args() or "--studio-candidate-smoke" in OS.get_cmdline_user_args() or "--studio-pilot-smoke" in OS.get_cmdline_user_args():
		call_deferred("_p11_smoke")
	elif "--studio-smoke" in OS.get_cmdline_user_args():
		call_deferred("_smoke")

func _label(parent: Node, value: String) -> Label:
	var result := Label.new()
	result.text = value
	parent.add_child(result)
	return result

func _button(parent: Node, value: String, callback: Callable) -> Button:
	var button := Button.new()
	button.text = value
	button.custom_minimum_size.y = 36
	parent.add_child(button)
	button.pressed.connect(callback)
	return button

func _option(parent: Node, title: String, items: Array, initial := 0) -> OptionButton:
	_label(parent,title)
	var opt := OptionButton.new()
	opt.custom_minimum_size.y = 35
	opt.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	for item in items:
		opt.add_item(str(item))
	opt.select(initial)
	parent.add_child(opt)
	return opt

func _check(parent: Node, title: String, initial: bool) -> CheckButton:
	var result := CheckButton.new()
	result.text = title
	result.button_pressed = initial
	parent.add_child(result)
	return result

func _make_view(parent: Node) -> Dictionary:
	var container := SubViewportContainer.new()
	container.stretch = true
	container.size_flags_vertical = Control.SIZE_EXPAND_FILL
	container.size_flags_horizontal = Control.SIZE_EXPAND_FILL
	container.mouse_filter = Control.MOUSE_FILTER_STOP
	parent.add_child(container)
	var viewport := SubViewport.new()
	viewport.size = Vector2i(400,400)
	viewport.own_world_3d = true
	viewport.msaa_3d = Viewport.MSAA_4X
	viewport.render_target_update_mode = SubViewport.UPDATE_ALWAYS
	container.add_child(viewport)
	var world := Node3D.new()
	viewport.add_child(world)
	var env := WorldEnvironment.new()
	env.environment = Environment.new()
	env.environment.background_mode = Environment.BG_COLOR
	env.environment.background_color = Color("53595e")
	env.environment.ambient_light_source = Environment.AMBIENT_SOURCE_COLOR
	env.environment.ambient_light_color = Color("e9e9e5")
	env.environment.ambient_light_energy = 0.65
	world.add_child(env)
	var sun := DirectionalLight3D.new()
	sun.rotation_degrees = Vector3(-52,-35,0)
	sun.light_energy = 1.25
	world.add_child(sun)
	var floor := MeshInstance3D.new()
	var plane := BoxMesh.new()
	plane.size = Vector3(50,0.12,50)
	floor.mesh = plane
	var mat := StandardMaterial3D.new()
	mat.albedo_color = Color("777f78")
	mat.roughness = 1.0
	floor.material_override = mat
	floor.position.y = -0.06
	world.add_child(floor)
	var camera := Camera3D.new()
	camera.projection = Camera3D.PROJECTION_ORTHOGONAL
	world.add_child(camera)
	camera.current = true
	var model_root := Node3D.new()
	world.add_child(model_root)
	container.gui_input.connect(_viewport_input)
	return {"container":container,"viewport":viewport,"sun":sun,"env":env,"floor":floor,"camera":camera,"root":model_root,"moving":[],"players":[],"stats":{}}

func _toggle_rig_corrections() -> void:
	rig_correction_mode = not rig_correction_mode
	pilot_mode = false
	candidate_mode = false
	_refresh_files()

func _open_candidate_submission() -> void:
	submit_dialog.popup_centered()

func _toggle_candidate_inbox() -> void:
	candidate_mode = not candidate_mode
	pilot_mode = false
	rig_correction_mode = false
	_refresh_files()

func _toggle_pilot() -> void:
	pilot_mode = not pilot_mode
	candidate_mode = not pilot_mode
	rig_correction_mode = false
	_refresh_files()

func _refresh_files() -> void:
	var selected := "" if source.selected <= 0 else source.get_item_text(source.selected)
	source.clear()
	local_paths.clear()
	if p11_mode:
		source.add_item("No model selected")
		p11_rows = P11Catalog.load_batch()
		if rig_correction_mode:
			p11_rows = RigCorrections.load_batch(p11_rows)
		elif candidate_mode:
			p11_rows = CandidateInbox.load_batch()
		elif pilot_mode:
			p11_rows = CandidateInbox.load_pilot()
		pilot_toggle.visible = candidate_mode or pilot_mode
		pilot_toggle.text = "Back to candidate inbox" if pilot_mode else "Technical pilot"
		candidate_toggle.text = "Back to P11 models" if candidate_mode else "Candidate inbox"
		correction_toggle.text = "Back to P11 models" if rig_correction_mode else "Rig corrections"
		p11_status = "P11 candidate assets: %d (review only)" % p11_rows.size() if not p11_rows.is_empty() else "No validated P11 assets installed"
		if candidate_mode:
			p11_status = "Candidate inbox: %d (review only)" % p11_rows.size()
		elif pilot_mode:
			p11_status = "Technical pilot: %d (not production art)" % p11_rows.size()
		for row in p11_rows:
			local_paths.append(row["path"])
			source.add_item(row["title"])
		source.select(1 if not p11_rows.is_empty() else 0)
		for i in range(1,source.item_count):
			if source.get_item_text(i)==selected:
				source.select(i)
		_rebuild()
		return
	source.add_item("Built-in diagnostics")
	catalog_count = 0
	catalog_status = "Legacy concepts retired"
	_read_reference_catalog()
	_read_extraction_catalog()
	_read_landmark_catalog()
	_read_environment_catalog()
	_read_evolution_catalog()
	_read_civic_catalog()
	_read_combat_catalog()
	_read_playtest_catalog()
	_read_settlement_expansion_catalog()
	_read_deposit_catalog()
	_read_tower_expansion_catalog()
	_read_ground_enemy_catalog()
	_read_air_enemy_catalog()
	_read_boss_catalog()
	_read_civilization_catalog()
	_read_infrastructure_catalog()
	_read_biome_catalog()
	_read_collectible_catalog()
	_read_projectile_catalog()
	_read_p8_batch()
	_read_p10_batch()
	var dir := DirAccess.open(MODEL_DIR)
	if dir != null:
		var files := dir.get_files()
		files.sort()
		for filename in files:
			if filename.get_extension().to_lower() == "glb" and not _is_legacy_concept(filename) and local_paths.size() < 100:
				local_paths.append(MODEL_DIR.path_join(filename))
				source.add_item("Local · " + filename)
	source.select(0)
	if not OS.get_cmdline_user_args().has("--studio-smoke"):
		if p10_start > 0:
			source.select(p10_start)
		elif p8_start > 0:
			source.select(p8_start)
		elif mixed_index > 0:
			source.select(mixed_index)
		elif reference_start > 0:
			source.select(reference_start)
	for i in range(1,source.item_count):
		if source.get_item_text(i) == selected:
			source.select(i)
	_rebuild()

func _read_p8_batch() -> void:
	p8_start = -1
	p8_rows = P8Batch.load_batch()
	p8_status = "P8 batch unavailable or invalid"
	if p8_rows.is_empty():
		return
	p8_start = source.item_count
	for row in p8_rows:
		local_paths.append(row["path"])
		source.add_item(row["title"])
	p8_status = "P8 batch: %d provisional models" % p8_rows.size()

func _read_p10_batch() -> void:
	p10_start = -1
	p10_rows = P8Batch.load_p10_batch()
	p10_status = "P10 batch unavailable or invalid"
	if p10_rows.is_empty():
		return
	p10_start = source.item_count
	for row in p10_rows:
		local_paths.append(row["path"])
		source.add_item(row["title"])
	p10_status = "P10 batch: %d provisional models" % p10_rows.size()

func _p10_previous_index() -> int:
	if not active_p10 or p8_start <= 0:
		return -1
	var id: String = p10_rows[source.selected-p10_start]["id"]
	for i in range(p8_rows.size()):
		if p8_rows[i]["id"] == id:
			return p8_start+i
	return -1

func _step_p8(direction: int) -> void:
	if p11_mode:
		if not p11_rows.is_empty():
			var offset := source.selected-1
			source.select(1+(posmod(offset+direction,p11_rows.size()) if offset>=0 else (0 if direction>0 else p11_rows.size()-1)))
			_rebuild()
		return
	var use_p10 := active_p10 or (not active_p8 and p10_start>0)
	var start := p10_start if use_p10 else p8_start
	var rows: Array = p10_rows if use_p10 else p8_rows
	if start <= 0 or rows.is_empty():
		return
	var offset := source.selected-start
	if offset<0 or offset>=rows.size():
		offset = 0 if direction > 0 else rows.size()-1
	else:
		offset = posmod(offset+direction,rows.size())
	source.select(start+offset)
	_rebuild()

func _is_legacy_concept(filename: String) -> bool:
	var pattern := RegEx.new()
	pattern.compile("^concept_(tower|extraction)_[ABCD]_(primitive|industrial)[.]glb$")
	return pattern.search(filename) != null

func _read_generated_catalog() -> void:
	catalog_count = 0
	catalog_revision = ""
	catalog_status = "Generated catalog not installed"
	var root_path := OS.get_environment("TOWER_CATALOG_ROOT")
	if root_path.is_empty():
		var home := OS.get_environment("HOME")
		if home.is_empty():
			return
		root_path = home.path_join("tower-build-cache/catalog")
	var pointer := root_path.path_join("current.json")
	var file := FileAccess.open(pointer,FileAccess.READ)
	if file == null:
		return
	if file.get_length() > 262144:
		catalog_status = "Generated catalog manifest too large"
		return
	var parsed: Variant = JSON.parse_string(file.get_as_text())
	file.close()
	catalog_status = "Generated catalog invalid"
	if not parsed is Dictionary or parsed.get("schema") != 1:
		return
	var generation: Variant = parsed.get("generation")
	var entries: Variant = parsed.get("models")
	var revision: Variant = parsed.get("verified_revision")
	var hex := RegEx.new()
	hex.compile("^[0-9a-f]{64}$")
	var sha := RegEx.new()
	sha.compile("^[0-9a-f]{40}$")
	var filename_pattern := RegEx.new()
	filename_pattern.compile("^[a-zA-Z0-9_-]+[.]glb$")
	if not generation is String or hex.search(generation) == null or not revision is String or sha.search(revision) == null:
		return
	if not entries is Array or entries.is_empty() or entries.size() > 100:
		return
	var verified_paths: Array[String] = []
	var verified_names: Array[String] = []
	for entry in entries:
		if not entry is Dictionary:
			return
		var filename: Variant = entry.get("file")
		var checksum: Variant = entry.get("sha256")
		if not filename is String or filename_pattern.search(filename) == null or not checksum is String or hex.search(checksum) == null:
			return
		if verified_names.has(filename):
			return
		var path := root_path.path_join("generations").path_join(generation).path_join("models").path_join(filename)
		var model := FileAccess.open(path,FileAccess.READ)
		if model == null or model.get_length() > MAX_GLB_BYTES or model.get_length() != entry.get("bytes"):
			return
		model.close()
		if FileAccess.get_sha256(path) != checksum:
			return
		verified_paths.append(path)
		verified_names.append(filename)
	for i in range(verified_paths.size()):
		local_paths.append(verified_paths[i])
		source.add_item("Generated · " + verified_names[i])
	catalog_count = verified_paths.size()
	catalog_revision = revision
	catalog_status = "%d generated models · %s" % [catalog_count,catalog_revision.left(8)]

func _read_reference_catalog() -> void:
	previous_reference_paths.clear()
	reference_count = 0
	reference_start = -1
	reference_revision = ""
	reference_status = "REF-01 not installed"
	var root_path := OS.get_environment("TOWER_REFERENCE_ROOT")
	if root_path.is_empty():
		var home := OS.get_environment("HOME")
		if home.is_empty():
			return
		root_path = home.path_join("tower-build-cache/reference-catalog")
	var file := FileAccess.open(root_path.path_join("current.json"),FileAccess.READ)
	if file == null:
		return
	reference_status = "REF-01 catalog invalid"
	if file.get_length() > 262144:
		return
	var parsed: Variant = JSON.parse_string(file.get_as_text())
	file.close()
	if not parsed is Dictionary or parsed.get("schema") != 1:
		return
	var hex := RegEx.new()
	hex.compile("^[0-9a-f]{64}$")
	var sha := RegEx.new()
	sha.compile("^[0-9a-f]{40}$")
	var generation: Variant = parsed.get("generation")
	var revision: Variant = parsed.get("verified_revision")
	var entries: Variant = parsed.get("models")
	if not generation is String or hex.search(generation) == null or not revision is String or sha.search(revision) == null:
		return
	if not entries is Array or entries.size() != 2:
		return
	var paths: Array[String] = []
	var names := ["ref01_starter_A.glb","ref01_starter_B.glb"]
	for i in range(2):
		var entry: Variant = entries[i]
		if not entry is Dictionary or entry.get("file") != names[i]:
			return
		var checksum: Variant = entry.get("sha256")
		if not checksum is String or hex.search(checksum) == null:
			return
		var path := root_path.path_join("generations").path_join(generation).path_join("models").path_join(names[i])
		var model := FileAccess.open(path,FileAccess.READ)
		if model == null or model.get_length() > MAX_GLB_BYTES or model.get_length() != entry.get("bytes"):
			return
		model.close()
		if FileAccess.get_sha256(path) != checksum:
			return
		paths.append(path)
	reference_start = source.item_count
	local_paths.append_array(paths)
	source.add_item("REF-01 A · Open timber trestle")
	source.add_item("REF-01 B · Enclosed timber plinth")
	reference_count = 2
	reference_revision = revision
	reference_status = "REF-01 · " + revision.left(8)
	_read_original_reference(root_path,generation)

func _read_extraction_catalog() -> void:
	extraction_count = 0
	extraction_start = -1
	extraction_status = "REF-02 not installed"
	var root_path := OS.get_environment("TOWER_EXTRACTION_ROOT")
	if root_path.is_empty():
		var home := OS.get_environment("HOME")
		if home.is_empty():
			return
		root_path = home.path_join("tower-build-cache/extraction-catalog")
	var file := FileAccess.open(root_path.path_join("current.json"),FileAccess.READ)
	if file == null:
		return
	extraction_status = "REF-02 catalog invalid"
	if file.get_length() > 262144:
		return
	var parsed: Variant = JSON.parse_string(file.get_as_text())
	file.close()
	if not parsed is Dictionary or parsed.get("schema") != 1:
		return
	var hex := RegEx.new()
	hex.compile("^[0-9a-f]{64}$")
	var sha := RegEx.new()
	sha.compile("^[0-9a-f]{40}$")
	var generation: Variant = parsed.get("generation")
	var revision: Variant = parsed.get("verified_revision")
	var entries: Variant = parsed.get("models")
	if not generation is String or hex.search(generation) == null or not revision is String or sha.search(revision) == null:
		return
	if not entries is Array or entries.size() != 2:
		return
	var paths: Array[String] = []
	var names := ["ref02_lumber.glb","ref02_quarry.glb"]
	for i in range(2):
		var entry: Variant = entries[i]
		if not entry is Dictionary or entry.get("file") != names[i]:
			return
		var checksum: Variant = entry.get("sha256")
		if not checksum is String or hex.search(checksum) == null:
			return
		var path := root_path.path_join("generations").path_join(generation).path_join("models").path_join(names[i])
		var model := FileAccess.open(path,FileAccess.READ)
		if model == null or model.get_length() > MAX_GLB_BYTES or model.get_length() != entry.get("bytes"):
			return
		model.close()
		if FileAccess.get_sha256(path) != checksum:
			return
		paths.append(path)
	extraction_start = source.item_count
	local_paths.append_array(paths)
	source.add_item("REF-02 · Lumber harvesting")
	source.add_item("REF-02 · Stone quarry")
	extraction_count = 2
	extraction_status = "REF-02 · " + revision.left(8)

func _read_landmark_catalog() -> void:
	landmark_count = 0
	landmark_start = -1
	landmark_status = "REF-03 not installed"
	var root_path := OS.get_environment("TOWER_LANDMARK_ROOT")
	if root_path.is_empty():
		var home := OS.get_environment("HOME")
		if home.is_empty():
			return
		root_path = home.path_join("tower-build-cache/landmark-catalog")
	var file := FileAccess.open(root_path.path_join("current.json"),FileAccess.READ)
	if file == null:
		return
	landmark_status = "REF-03 catalog invalid"
	if file.get_length() > 262144:
		return
	var parsed: Variant = JSON.parse_string(file.get_as_text())
	file.close()
	if not parsed is Dictionary or parsed.get("schema") != 1:
		return
	var hex := RegEx.new()
	hex.compile("^[0-9a-f]{64}$")
	var sha := RegEx.new()
	sha.compile("^[0-9a-f]{40}$")
	var generation: Variant = parsed.get("generation")
	var revision: Variant = parsed.get("verified_revision")
	var entries: Variant = parsed.get("models")
	if not generation is String or hex.search(generation) == null or not revision is String or sha.search(revision) == null:
		return
	if not entries is Array or entries.size() != 2:
		return
	var paths: Array[String] = []
	var names := ["ref03_hq.glb","ref03_raw-warehouse.glb"]
	for i in range(2):
		var entry: Variant = entries[i]
		if not entry is Dictionary or entry.get("file") != names[i]:
			return
		var checksum: Variant = entry.get("sha256")
		if not checksum is String or hex.search(checksum) == null:
			return
		var path := root_path.path_join("generations").path_join(generation).path_join("models").path_join(names[i])
		var model := FileAccess.open(path,FileAccess.READ)
		if model == null or model.get_length() > MAX_GLB_BYTES or model.get_length() != entry.get("bytes"):
			return
		model.close()
		if FileAccess.get_sha256(path) != checksum:
			return
		paths.append(path)
	landmark_start = source.item_count
	local_paths.append_array(paths)
	source.add_item("REF-03 · Headquarters")
	source.add_item("REF-03 · Raw warehouse")
	landmark_count = 2
	landmark_status = "REF-03 · " + revision.left(8)

func _read_civic_catalog() -> void:
	civic_count = 0
	civic_start = -1
	civic_status = "A04 not installed"
	var root_path := OS.get_environment("TOWER_CIVIC_ROOT")
	if root_path.is_empty():
		var home := OS.get_environment("HOME")
		if home.is_empty():
			return
		root_path = home.path_join("tower-build-cache/civic-catalog")
	var file := FileAccess.open(root_path.path_join("current.json"),FileAccess.READ)
	if file == null:
		return
	civic_status = "A04 catalog invalid"
	if file.get_length() > 262144:
		return
	var parsed: Variant = JSON.parse_string(file.get_as_text())
	file.close()
	if not parsed is Dictionary or parsed.get("schema") != 1:
		return
	var hex := RegEx.new()
	hex.compile("^[0-9a-f]{64}$")
	var sha := RegEx.new()
	sha.compile("^[0-9a-f]{40}$")
	var generation: Variant = parsed.get("generation")
	var revision: Variant = parsed.get("verified_revision")
	var entries: Variant = parsed.get("models")
	if not generation is String or hex.search(generation) == null or not revision is String or sha.search(revision) == null:
		return
	if not entries is Array or entries.size() != 2:
		return
	var paths: Array[String] = []
	var names := ["a04_tower-research.glb","a04_commanders.glb"]
	for i in range(2):
		var entry: Variant = entries[i]
		if not entry is Dictionary or entry.get("file") != names[i]:
			return
		var checksum: Variant = entry.get("sha256")
		if not checksum is String or hex.search(checksum) == null:
			return
		var path := root_path.path_join("generations").path_join(generation).path_join("models").path_join(names[i])
		var model := FileAccess.open(path,FileAccess.READ)
		if model == null or model.get_length() > MAX_GLB_BYTES or model.get_length() != entry.get("bytes"):
			return
		model.close()
		if FileAccess.get_sha256(path) != checksum:
			return
		paths.append(path)
	civic_start = source.item_count
	local_paths.append_array(paths)
	source.add_item("A04 · Tower Research")
	source.add_item("A04 · Commanders")
	civic_count = 2
	civic_status = "A04 · " + revision.left(8)

func _read_combat_catalog() -> void:
	combat_count = 0
	combat_start = -1
	combat_status = "P0 not installed"
	var root_path := OS.get_environment("TOWER_COMBAT_ROOT")
	if root_path.is_empty():
		var home := OS.get_environment("HOME")
		if home.is_empty():
			return
		root_path = home.path_join("tower-build-cache/combat-catalog")
	var file := FileAccess.open(root_path.path_join("current.json"),FileAccess.READ)
	if file == null:
		return
	combat_status = "P0 catalog invalid"
	if file.get_length() > 262144:
		return
	var parsed: Variant = JSON.parse_string(file.get_as_text())
	file.close()
	if not parsed is Dictionary or parsed.get("schema") != 1:
		return
	var hex := RegEx.new()
	hex.compile("^[0-9a-f]{64}$")
	var sha := RegEx.new()
	sha.compile("^[0-9a-f]{40}$")
	var generation: Variant = parsed.get("generation")
	var revision: Variant = parsed.get("verified_revision")
	var entries: Variant = parsed.get("models")
	if not generation is String or hex.search(generation) == null or not revision is String or sha.search(revision) == null:
		return
	if not entries is Array or entries.size() != 8:
		return
	var paths: Array[String] = []
	var names := ["p0_heavy-ballista.glb","p0_slowing-tower.glb","p0_anti-air-tower.glb","p0_starter-commander.glb","p0_preview-dual.glb","p0_preview-burn.glb","p0_preview-poison.glb","p0_preview-slow.glb"]
	for i in range(8):
		var entry: Variant = entries[i]
		if not entry is Dictionary or entry.get("file") != names[i]:
			return
		var checksum: Variant = entry.get("sha256")
		if not checksum is String or hex.search(checksum) == null:
			return
		var path := root_path.path_join("generations").path_join(generation).path_join("models").path_join(names[i])
		var model := FileAccess.open(path,FileAccess.READ)
		if model == null or model.get_length() > MAX_GLB_BYTES or model.get_length() != entry.get("bytes"):
			return
		model.close()
		if FileAccess.get_sha256(path) != checksum:
			return
		paths.append(path)
	combat_start = source.item_count
	local_paths.append_array(paths)
	for title in ["Heavy Ballista","Slowing Tower","Anti-Air Tower","Starter Commander","Preview Dual","Preview Burn","Preview Poison","Preview Slow"]:
		source.add_item("P0 · "+title)
	combat_count = 8
	combat_status = "P0 · " + revision.left(8)

func _read_playtest_catalog() -> void:
	playtest_count = 0
	playtest_start = -1
	playtest_status = "P0 not installed"
	var root_path := OS.get_environment("TOWER_PLAYTEST_ROOT")
	if root_path.is_empty():
		var home := OS.get_environment("HOME")
		if home.is_empty():
			return
		root_path = home.path_join("tower-build-cache/playtest-catalog")
	var file := FileAccess.open(root_path.path_join("current.json"),FileAccess.READ)
	if file == null:
		return
	playtest_status = "P0 catalog invalid"
	if file.get_length() > 262144:
		return
	var parsed: Variant = JSON.parse_string(file.get_as_text())
	file.close()
	if not parsed is Dictionary or parsed.get("schema") != 1:
		return
	var hex := RegEx.new()
	hex.compile("^[0-9a-f]{64}$")
	var sha := RegEx.new()
	sha.compile("^[0-9a-f]{40}$")
	var generation: Variant = parsed.get("generation")
	var revision: Variant = parsed.get("verified_revision")
	var entries: Variant = parsed.get("models")
	if not generation is String or hex.search(generation) == null or not revision is String or sha.search(revision) == null:
		return
	if not entries is Array or entries.size() != 9:
		return
	var paths: Array[String] = []
	var names := ["p0_copper-mine.glb","p0_iron-mine.glb","p0_crafted-warehouse.glb","p0_workshop.glb","p0_guard.glb","p0_mini-guardian.glb","p0_final-guardian.glb","p0_winged-scout.glb","p0_swift-flier.glb"]
	for i in range(9):
		var entry: Variant = entries[i]
		if not entry is Dictionary or entry.get("file") != names[i]:
			return
		var checksum: Variant = entry.get("sha256")
		if not checksum is String or hex.search(checksum) == null:
			return
		var path := root_path.path_join("generations").path_join(generation).path_join("models").path_join(names[i])
		var model := FileAccess.open(path,FileAccess.READ)
		if model == null or model.get_length() > MAX_GLB_BYTES or model.get_length() != entry.get("bytes"):
			return
		model.close()
		if FileAccess.get_sha256(path) != checksum:
			return
		paths.append(path)
	playtest_start = source.item_count
	local_paths.append_array(paths)
	for title in ["Copper Mine","Iron Mine","Crafted Warehouse","Workshop","Guard","Mini Guardian","Final Guardian","Winged Scout","Swift Flier"]:
		source.add_item("P0 · "+title)
	playtest_count = 9
	playtest_status = "P0 · " + revision.left(8)

func _read_settlement_expansion_catalog() -> void:
	settlement_expansion_count = 0
	settlement_expansion_start = -1
	settlement_expansion_status = "P1 not installed"
	var root_path := OS.get_environment("TOWER_SETTLEMENT_EXPANSION_ROOT")
	if root_path.is_empty():
		var home := OS.get_environment("HOME")
		if home.is_empty():
			return
		root_path = home.path_join("tower-build-cache/settlement-expansion-catalog")
	var file := FileAccess.open(root_path.path_join("current.json"),FileAccess.READ)
	if file == null:
		return
	settlement_expansion_status = "P1 catalog invalid"
	if file.get_length() > 262144:
		return
	var parsed: Variant = JSON.parse_string(file.get_as_text())
	file.close()
	if not parsed is Dictionary or parsed.get("schema") != 1:
		return
	var hex := RegEx.new()
	hex.compile("^[0-9a-f]{64}$")
	var sha := RegEx.new()
	sha.compile("^[0-9a-f]{40}$")
	var generation: Variant = parsed.get("generation")
	var revision: Variant = parsed.get("verified_revision")
	var entries: Variant = parsed.get("models")
	if not generation is String or hex.search(generation) == null or not revision is String or sha.search(revision) == null:
		return
	if not entries is Array or entries.size() != 9:
		return
	var paths: Array[String] = []
	var names := ["p1_mission-board.glb","p1_coal-mine.glb","p1_oil-pump.glb","p1_lumber-mill.glb","p1_stone-processing-plant.glb","p1_smelter.glb","p1_manufacturing-plant.glb","p1_oil-refinery.glb","p1_liquid-storage-tank.glb"]
	for i in range(9):
		var entry: Variant = entries[i]
		if not entry is Dictionary or entry.get("file") != names[i]:
			return
		var checksum: Variant = entry.get("sha256")
		if not checksum is String or hex.search(checksum) == null:
			return
		var path := root_path.path_join("generations").path_join(generation).path_join("models").path_join(names[i])
		var model := FileAccess.open(path,FileAccess.READ)
		if model == null or model.get_length() > MAX_GLB_BYTES or model.get_length() != entry.get("bytes"):
			return
		model.close()
		if FileAccess.get_sha256(path) != checksum:
			return
		paths.append(path)
	settlement_expansion_start = source.item_count
	local_paths.append_array(paths)
	for title in ["Mission Board","Coal Mine","Oil Pump","Lumber Mill","Stone Processing Plant","Smelter","Manufacturing Plant","Oil Refinery","Liquid Storage Tank"]:
		source.add_item("P1 · "+title)
	settlement_expansion_count = 9
	settlement_expansion_status = "P1 · " + revision.left(8)

func _read_deposit_catalog() -> void:
	deposit_count = 0
	deposit_start = -1
	deposit_status = "P1 not installed"
	var root_path := OS.get_environment("TOWER_DEPOSIT_ROOT")
	if root_path.is_empty():
		var home := OS.get_environment("HOME")
		if home.is_empty():
			return
		root_path = home.path_join("tower-build-cache/deposit-catalog")
	var file := FileAccess.open(root_path.path_join("current.json"),FileAccess.READ)
	if file == null:
		return
	deposit_status = "P1 catalog invalid"
	if file.get_length() > 262144:
		return
	var parsed: Variant = JSON.parse_string(file.get_as_text())
	file.close()
	if not parsed is Dictionary or parsed.get("schema") != 1:
		return
	var hex := RegEx.new()
	hex.compile("^[0-9a-f]{64}$")
	var sha := RegEx.new()
	sha.compile("^[0-9a-f]{40}$")
	var generation: Variant = parsed.get("generation")
	var revision: Variant = parsed.get("verified_revision")
	var entries: Variant = parsed.get("models")
	if not generation is String or hex.search(generation) == null or not revision is String or sha.search(revision) == null:
		return
	if not entries is Array or entries.size() != 2:
		return
	var paths: Array[String] = []
	var names := ["p1_deposit_coal.glb","p1_deposit_oil.glb"]
	for i in range(2):
		var entry: Variant = entries[i]
		if not entry is Dictionary or entry.get("file") != names[i]:
			return
		var checksum: Variant = entry.get("sha256")
		if not checksum is String or hex.search(checksum) == null:
			return
		var path := root_path.path_join("generations").path_join(generation).path_join("models").path_join(names[i])
		var model := FileAccess.open(path,FileAccess.READ)
		if model == null or model.get_length() > MAX_GLB_BYTES or model.get_length() != entry.get("bytes"):
			return
		model.close()
		if FileAccess.get_sha256(path) != checksum:
			return
		paths.append(path)
	deposit_start = source.item_count
	local_paths.append_array(paths)
	for title in ["Coal Deposit","Oil Deposit"]:
		source.add_item("P1 · "+title)
	deposit_count = 2
	deposit_status = "P1 · " + revision.left(8)

func _read_tower_expansion_catalog() -> void:
	tower_expansion_count = 0
	tower_expansion_start = -1
	tower_expansion_status = "P2 not installed"
	var root_path := OS.get_environment("TOWER_TOWER_EXPANSION_ROOT")
	if root_path.is_empty():
		var home := OS.get_environment("HOME")
		if home.is_empty():
			return
		root_path = home.path_join("tower-build-cache/tower-expansion-catalog")
	var file := FileAccess.open(root_path.path_join("current.json"),FileAccess.READ)
	if file == null:
		return
	tower_expansion_status = "P2 catalog invalid"
	if file.get_length() > 262144:
		return
	var parsed: Variant = JSON.parse_string(file.get_as_text())
	file.close()
	if not parsed is Dictionary or parsed.get("schema") != 1:
		return
	var hex := RegEx.new()
	hex.compile("^[0-9a-f]{64}$")
	var sha := RegEx.new()
	sha.compile("^[0-9a-f]{40}$")
	var generation: Variant = parsed.get("generation")
	var revision: Variant = parsed.get("verified_revision")
	var entries: Variant = parsed.get("models")
	if not generation is String or hex.search(generation) == null or not revision is String or sha.search(revision) == null:
		return
	if not entries is Array or entries.size() != 16:
		return
	var paths: Array[String] = []
	var names := ["p2_cannon-tower.glb","p2_mortar-tower.glb","p2_battle-ship.glb","p2_gun-tower.glb","p2_flamethrower-tower.glb","p2_rocket-tower.glb","p2_machine-gun.glb","p2_poison-tower.glb","p2_sniper-tower.glb","p2_laser-tower.glb","p2_tesla-tower.glb","p2_railgun-tower.glb","p2_freezing-tower.glb","p2_booster-tower.glb","p2_road-defense-tower.glb","p2_coin-farm.glb"]
	for i in range(16):
		var entry: Variant = entries[i]
		if not entry is Dictionary or entry.get("file") != names[i]:
			return
		var checksum: Variant = entry.get("sha256")
		if not checksum is String or hex.search(checksum) == null:
			return
		var path := root_path.path_join("generations").path_join(generation).path_join("models").path_join(names[i])
		var model := FileAccess.open(path,FileAccess.READ)
		if model == null or model.get_length() > MAX_GLB_BYTES or model.get_length() != entry.get("bytes"):
			return
		model.close()
		if FileAccess.get_sha256(path) != checksum:
			return
		paths.append(path)
	tower_expansion_start = source.item_count
	local_paths.append_array(paths)
	for title in ["Cannon Tower","Mortar Tower","Battle Ship","Gun Tower","Flamethrower Tower","Rocket Tower","Machine Gun","Poison Tower","Sniper Tower","Laser Tower","Tesla Tower","Railgun Tower","Freezing Tower","Booster Tower","Road Defense Tower","Coin Farm"]:
		source.add_item("P2 · "+title)
	tower_expansion_count = 16
	tower_expansion_status = "P2 · " + revision.left(8)

func _read_ground_enemy_catalog() -> void:
	ground_enemy_count = 0
	ground_enemy_start = -1
	ground_enemy_status = "P3 not installed"
	var root_path := OS.get_environment("TOWER_GROUND_ENEMY_ROOT")
	if root_path.is_empty():
		var home := OS.get_environment("HOME")
		if home.is_empty():
			return
		root_path = home.path_join("tower-build-cache/ground-enemy-catalog")
	var file := FileAccess.open(root_path.path_join("current.json"),FileAccess.READ)
	if file == null:
		return
	ground_enemy_status = "P3 catalog invalid"
	if file.get_length() > 262144:
		return
	var parsed: Variant = JSON.parse_string(file.get_as_text())
	file.close()
	if not parsed is Dictionary or parsed.get("schema") != 1:
		return
	var hex := RegEx.new()
	hex.compile("^[0-9a-f]{64}$")
	var sha := RegEx.new()
	sha.compile("^[0-9a-f]{40}$")
	var generation: Variant = parsed.get("generation")
	var revision: Variant = parsed.get("verified_revision")
	var entries: Variant = parsed.get("models")
	if not generation is String or hex.search(generation) == null or not revision is String or sha.search(revision) == null:
		return
	if not entries is Array or entries.size() != 12:
		return
	var paths: Array[String] = []
	var names := ["p3_crawler.glb","p3_giant-insect.glb","p3_runner.glb","p3_wild-beast.glb","p3_armored-beast.glb","p3_raider.glb","p3_mechanical-walker.glb","p3_armored-vehicle.glb","p3_combat-robot.glb","p3_advanced-combat-robot.glb","p3_experimental-organism.glb","p3_energy-entity.glb"]
	for i in range(12):
		var entry: Variant = entries[i]
		if not entry is Dictionary or entry.get("file") != names[i]:
			return
		var checksum: Variant = entry.get("sha256")
		if not checksum is String or hex.search(checksum) == null:
			return
		var path := root_path.path_join("generations").path_join(generation).path_join("models").path_join(names[i])
		var model := FileAccess.open(path,FileAccess.READ)
		if model == null or model.get_length() > MAX_GLB_BYTES or model.get_length() != entry.get("bytes"):
			return
		model.close()
		if FileAccess.get_sha256(path) != checksum:
			return
		paths.append(path)
	ground_enemy_start = source.item_count
	local_paths.append_array(paths)
	for title in ["Crawler","Giant Insect","Runner","Wild Beast","Armored Beast","Raider","Mechanical Walker","Armored Vehicle","Combat Robot","Advanced Combat Robot","Experimental Organism","Energy Entity"]:
		source.add_item("P3 · "+title)
	ground_enemy_count = 12
	ground_enemy_status = "P3 · " + revision.left(8)

func _read_air_enemy_catalog() -> void:
	air_enemy_count = 0
	air_enemy_start = -1
	air_enemy_status = "P3 not installed"
	var root_path := OS.get_environment("TOWER_AIR_ENEMY_ROOT")
	if root_path.is_empty():
		var home := OS.get_environment("HOME")
		if home.is_empty():
			return
		root_path = home.path_join("tower-build-cache/air-enemy-catalog")
	var file := FileAccess.open(root_path.path_join("current.json"),FileAccess.READ)
	if file == null:
		return
	air_enemy_status = "P3 catalog invalid"
	if file.get_length() > 262144:
		return
	var parsed: Variant = JSON.parse_string(file.get_as_text())
	file.close()
	if not parsed is Dictionary or parsed.get("schema") != 1:
		return
	var hex := RegEx.new()
	hex.compile("^[0-9a-f]{64}$")
	var sha := RegEx.new()
	sha.compile("^[0-9a-f]{40}$")
	var generation: Variant = parsed.get("generation")
	var revision: Variant = parsed.get("verified_revision")
	var entries: Variant = parsed.get("models")
	if not generation is String or hex.search(generation) == null or not revision is String or sha.search(revision) == null:
		return
	if not entries is Array or entries.size() != 8:
		return
	var paths: Array[String] = []
	var names := ["p3_flying-insect.glb","p3_recon-drone.glb","p3_combat-drone.glb","p3_energy-drone.glb","p3_large-flying-creature.glb","p3_armored-aircraft.glb","p3_assault-gunship.glb","p3_experimental-aircraft.glb"]
	for i in range(8):
		var entry: Variant = entries[i]
		if not entry is Dictionary or entry.get("file") != names[i]:
			return
		var checksum: Variant = entry.get("sha256")
		if not checksum is String or hex.search(checksum) == null:
			return
		var path := root_path.path_join("generations").path_join(generation).path_join("models").path_join(names[i])
		var model := FileAccess.open(path,FileAccess.READ)
		if model == null or model.get_length() > MAX_GLB_BYTES or model.get_length() != entry.get("bytes"):
			return
		model.close()
		if FileAccess.get_sha256(path) != checksum:
			return
		paths.append(path)
	air_enemy_start = source.item_count
	local_paths.append_array(paths)
	for title in ["Flying Insect","Recon Drone","Combat Drone","Energy Drone","Large Flying Creature","Armored Aircraft","Assault Gunship","Experimental Aircraft"]:
		source.add_item("P3 · "+title)
	air_enemy_count = 8
	air_enemy_status = "P3 · " + revision.left(8)

func _read_boss_catalog() -> void:
	boss_count = 0
	boss_start = -1
	boss_status = "P3 not installed"
	var root_path := OS.get_environment("TOWER_BOSS_ROOT")
	if root_path.is_empty():
		var home := OS.get_environment("HOME")
		if home.is_empty():
			return
		root_path = home.path_join("tower-build-cache/boss-catalog")
	var file := FileAccess.open(root_path.path_join("current.json"),FileAccess.READ)
	if file == null:
		return
	boss_status = "P3 catalog invalid"
	if file.get_length() > 262144:
		return
	var parsed: Variant = JSON.parse_string(file.get_as_text())
	file.close()
	if not parsed is Dictionary or parsed.get("schema") != 1:
		return
	var hex := RegEx.new()
	hex.compile("^[0-9a-f]{64}$")
	var sha := RegEx.new()
	sha.compile("^[0-9a-f]{40}$")
	var generation: Variant = parsed.get("generation")
	var revision: Variant = parsed.get("verified_revision")
	var entries: Variant = parsed.get("models")
	if not generation is String or hex.search(generation) == null or not revision is String or sha.search(revision) == null:
		return
	if not entries is Array or entries.size() != 8:
		return
	var paths: Array[String] = []
	var names := ["p3_giant-crawler.glb","p3_armored-beast-alpha.glb","p3_heavy-mechanical-walker.glb","p3_experimental-guardian.glb","p3_colossal-insect.glb","p3_mechanical-behemoth.glb","p3_war-machine.glb","p3_energy-anomaly.glb"]
	for i in range(8):
		var entry: Variant = entries[i]
		if not entry is Dictionary or entry.get("file") != names[i]:
			return
		var checksum: Variant = entry.get("sha256")
		if not checksum is String or hex.search(checksum) == null:
			return
		var path := root_path.path_join("generations").path_join(generation).path_join("models").path_join(names[i])
		var model := FileAccess.open(path,FileAccess.READ)
		if model == null or model.get_length() > MAX_GLB_BYTES or model.get_length() != entry.get("bytes"):
			return
		model.close()
		if FileAccess.get_sha256(path) != checksum:
			return
		paths.append(path)
	boss_start = source.item_count
	local_paths.append_array(paths)
	for title in ["Giant Crawler","Armored Beast Alpha","Heavy Mechanical Walker","Experimental Guardian","Colossal Insect","Mechanical Behemoth","War Machine","Energy Anomaly"]:
		source.add_item("P3 · "+title)
	boss_count = 8
	boss_status = "P3 · " + revision.left(8)

func _read_civilization_catalog() -> void:
	civilization_count = 0
	civilization_start = -1
	civilization_status = "P4 not installed"
	var root_path := OS.get_environment("TOWER_CIVILIZATION_ROOT")
	if root_path.is_empty():
		var home := OS.get_environment("HOME")
		if home.is_empty():
			return
		root_path = home.path_join("tower-build-cache/civilization-catalog")
	var file := FileAccess.open(root_path.path_join("current.json"),FileAccess.READ)
	if file == null:
		return
	civilization_status = "P4 catalog invalid"
	if file.get_length() > 262144:
		return
	var parsed: Variant = JSON.parse_string(file.get_as_text())
	file.close()
	if not parsed is Dictionary or parsed.get("schema") != 1:
		return
	var hex := RegEx.new()
	hex.compile("^[0-9a-f]{64}$")
	var sha := RegEx.new()
	sha.compile("^[0-9a-f]{40}$")
	var generation: Variant = parsed.get("generation")
	var revision: Variant = parsed.get("verified_revision")
	var entries: Variant = parsed.get("models")
	if not generation is String or hex.search(generation) == null or not revision is String or sha.search(revision) == null:
		return
	if not entries is Array or entries.size() != 9:
		return
	var paths: Array[String] = []
	var names := ["p4_hq-t2.glb","p4_hq-t3.glb","p4_hq-t4.glb","p4_basic-generator.glb","p4_oil-power-plant.glb","p4_solar-panel-station.glb","p4_wind-turbine.glb","p4_hydroelectric-power-plant.glb","p4_fusion-reactor.glb"]
	for i in range(9):
		var entry: Variant = entries[i]
		if not entry is Dictionary or entry.get("file") != names[i]:
			return
		var checksum: Variant = entry.get("sha256")
		if not checksum is String or hex.search(checksum) == null:
			return
		var path := root_path.path_join("generations").path_join(generation).path_join("models").path_join(names[i])
		var model := FileAccess.open(path,FileAccess.READ)
		if model == null or model.get_length() > MAX_GLB_BYTES or model.get_length() != entry.get("bytes"):
			return
		model.close()
		if FileAccess.get_sha256(path) != checksum:
			return
		paths.append(path)
	civilization_start = source.item_count
	local_paths.append_array(paths)
	for title in ["HQ T2 Industrial","HQ T3 Modern","HQ T4 Futuristic","Basic Generator","Oil Power Plant","Solar Panel Station","Wind Turbine","Hydroelectric Power Plant","Fusion Reactor"]:
		source.add_item("P4 · "+title)
	civilization_count = 9
	civilization_status = "P4 · " + revision.left(8)

func _read_infrastructure_catalog() -> void:
	infrastructure_count = 0
	infrastructure_start = -1
	infrastructure_status = "P4 not installed"
	var root_path := OS.get_environment("TOWER_INFRASTRUCTURE_ROOT")
	if root_path.is_empty():
		var home := OS.get_environment("HOME")
		if home.is_empty():
			return
		root_path = home.path_join("tower-build-cache/infrastructure-catalog")
	var file := FileAccess.open(root_path.path_join("current.json"),FileAccess.READ)
	if file == null:
		return
	infrastructure_status = "P4 catalog invalid"
	if file.get_length() > 262144:
		return
	var parsed: Variant = JSON.parse_string(file.get_as_text())
	file.close()
	if not parsed is Dictionary or parsed.get("schema") != 1:
		return
	var hex := RegEx.new()
	hex.compile("^[0-9a-f]{64}$")
	var sha := RegEx.new()
	sha.compile("^[0-9a-f]{40}$")
	var generation: Variant = parsed.get("generation")
	var revision: Variant = parsed.get("verified_revision")
	var entries: Variant = parsed.get("models")
	if not generation is String or hex.search(generation) == null or not revision is String or sha.search(revision) == null:
		return
	if not entries is Array or entries.size() != 9:
		return
	var paths: Array[String] = []
	var names := ["p4_paved-road.glb","p4_bridge.glb","p4_conveyor-belt.glb","p4_worker-housing.glb","p4_mech-workshop.glb","p4_drone-command.glb","p4_worker.glb","p4_mech-vehicle.glb","p4_settlement-drone.glb"]
	for i in range(9):
		var entry: Variant = entries[i]
		if not entry is Dictionary or entry.get("file") != names[i]:
			return
		var checksum: Variant = entry.get("sha256")
		if not checksum is String or hex.search(checksum) == null:
			return
		var path := root_path.path_join("generations").path_join(generation).path_join("models").path_join(names[i])
		var model := FileAccess.open(path,FileAccess.READ)
		if model == null or model.get_length() > MAX_GLB_BYTES or model.get_length() != entry.get("bytes"):
			return
		model.close()
		if FileAccess.get_sha256(path) != checksum:
			return
		paths.append(path)
	infrastructure_start = source.item_count
	local_paths.append_array(paths)
	for title in ["Paved Road","Bridge","Conveyor Belt","Worker Housing","Mech Workshop","Drone Command","Worker","Mech Vehicle","Settlement Drone"]:
		source.add_item("P4 · "+title)
	infrastructure_count = 9
	infrastructure_status = "P4 · " + revision.left(8)

func _read_biome_catalog() -> void:
	biome_count = 0
	biome_start = -1
	biome_status = "P4 not installed"
	var root_path := OS.get_environment("TOWER_BIOME_ROOT")
	if root_path.is_empty():
		var home := OS.get_environment("HOME")
		if home.is_empty():
			return
		root_path = home.path_join("tower-build-cache/biome-catalog")
	var file := FileAccess.open(root_path.path_join("current.json"),FileAccess.READ)
	if file == null:
		return
	biome_status = "P4 catalog invalid"
	if file.get_length() > 262144:
		return
	var parsed: Variant = JSON.parse_string(file.get_as_text())
	file.close()
	if not parsed is Dictionary or parsed.get("schema") != 1:
		return
	var hex := RegEx.new()
	hex.compile("^[0-9a-f]{64}$")
	var sha := RegEx.new()
	sha.compile("^[0-9a-f]{40}$")
	var generation: Variant = parsed.get("generation")
	var revision: Variant = parsed.get("verified_revision")
	var entries: Variant = parsed.get("models")
	if not generation is String or hex.search(generation) == null or not revision is String or sha.search(revision) == null:
		return
	if not entries is Array or entries.size() != 11:
		return
	var paths: Array[String] = []
	var names := ["p4_hill.glb","p4_river-straight.glb","p4_river-bend.glb","p4_path-intersection.glb","p4_natural-obstacle.glb","p4_grassland.glb","p4_temperate-forest.glb","p4_mountainous-region.glb","p4_desert.glb","p4_frozen-region.glb","p4_volcanic-region.glb"]
	for i in range(11):
		var entry: Variant = entries[i]
		if not entry is Dictionary or entry.get("file") != names[i]:
			return
		var checksum: Variant = entry.get("sha256")
		if not checksum is String or hex.search(checksum) == null:
			return
		var path := root_path.path_join("generations").path_join(generation).path_join("models").path_join(names[i])
		var model := FileAccess.open(path,FileAccess.READ)
		if model == null or model.get_length() > MAX_GLB_BYTES or model.get_length() != entry.get("bytes"):
			return
		model.close()
		if FileAccess.get_sha256(path) != checksum:
			return
		paths.append(path)
	biome_start = source.item_count
	local_paths.append_array(paths)
	for title in ["Hill","River Straight","River Bend","Path Intersection","Natural Obstacle","Grassland","Temperate Forest","Mountainous Region","Desert","Frozen Region","Volcanic Region"]:
		source.add_item("P4 · "+title)
	biome_count = 11
	biome_status = "P4 · " + revision.left(8)

func _read_collectible_catalog() -> void:
	collectible_count = 0
	collectible_start = -1
	collectible_status = "P5 not installed"
	var root_path := OS.get_environment("TOWER_COLLECTIBLE_ROOT")
	if root_path.is_empty():
		var home := OS.get_environment("HOME")
		if home.is_empty():
			return
		root_path = home.path_join("tower-build-cache/collectible-catalog")
	var file := FileAccess.open(root_path.path_join("current.json"),FileAccess.READ)
	if file == null:
		return
	collectible_status = "P5 catalog invalid"
	if file.get_length() > 262144:
		return
	var parsed: Variant = JSON.parse_string(file.get_as_text())
	file.close()
	if not parsed is Dictionary or parsed.get("schema") != 1:
		return
	var hex := RegEx.new()
	hex.compile("^[0-9a-f]{64}$")
	var sha := RegEx.new()
	sha.compile("^[0-9a-f]{40}$")
	var generation: Variant = parsed.get("generation")
	var revision: Variant = parsed.get("verified_revision")
	var entries: Variant = parsed.get("models")
	if not generation is String or hex.search(generation) == null or not revision is String or sha.search(revision) == null:
		return
	if not entries is Array or entries.size() != 9:
		return
	var paths: Array[String] = []
	var names := ["p5_commander-chest.glb","p5_mod-chest.glb","p5_commander-mod.glb","p5_buried-commander-chest.glb","p5_buried-mod-chest.glb","p5_coin.glb","p5_gem.glb","p5_key.glb","p5_xp.glb"]
	for i in range(9):
		var entry: Variant = entries[i]
		if not entry is Dictionary or entry.get("file") != names[i]:
			return
		var checksum: Variant = entry.get("sha256")
		if not checksum is String or hex.search(checksum) == null:
			return
		var path := root_path.path_join("generations").path_join(generation).path_join("models").path_join(names[i])
		var model := FileAccess.open(path,FileAccess.READ)
		if model == null or model.get_length() > MAX_GLB_BYTES or model.get_length() != entry.get("bytes"):
			return
		model.close()
		if FileAccess.get_sha256(path) != checksum:
			return
		paths.append(path)
	collectible_start = source.item_count
	local_paths.append_array(paths)
	for title in ["Commander Chest","Mod Chest","Commander Mod","Buried Commander Chest","Buried Mod Chest","Coin","Gem","Key","XP"]:
		source.add_item("P5 · "+title)
	collectible_count = 9
	collectible_status = "P5 · " + revision.left(8)

func _read_projectile_catalog() -> void:
	projectile_count = 0
	projectile_start = -1
	projectile_status = "P5 not installed"
	var root_path := OS.get_environment("TOWER_PROJECTILE_ROOT")
	if root_path.is_empty():
		var home := OS.get_environment("HOME")
		if home.is_empty():
			return
		root_path = home.path_join("tower-build-cache/projectile-catalog")
	var file := FileAccess.open(root_path.path_join("current.json"),FileAccess.READ)
	if file == null:
		return
	projectile_status = "P5 catalog invalid"
	if file.get_length() > 262144:
		return
	var parsed: Variant = JSON.parse_string(file.get_as_text())
	file.close()
	if not parsed is Dictionary or parsed.get("schema") != 1:
		return
	var hex := RegEx.new()
	hex.compile("^[0-9a-f]{64}$")
	var sha := RegEx.new()
	sha.compile("^[0-9a-f]{40}$")
	var generation: Variant = parsed.get("generation")
	var revision: Variant = parsed.get("verified_revision")
	var entries: Variant = parsed.get("models")
	if not generation is String or hex.search(generation) == null or not revision is String or sha.search(revision) == null:
		return
	if not entries is Array or entries.size() != 14:
		return
	var paths: Array[String] = []
	var names := ["p5_arrow.glb","p5_cannonball.glb","p5_bullet.glb","p5_sniper-round.glb","p5_rocket.glb","p5_missile.glb","p5_mortar-shell.glb","p5_electrical-arc.glb","p5_laser-beam.glb","p5_railgun-projectile.glb","p5_poison-projectile.glb","p5_freezing-projectile.glb","p5_road-spikes.glb","p5_mechanical-trap.glb"]
	for i in range(14):
		var entry: Variant = entries[i]
		if not entry is Dictionary or entry.get("file") != names[i]:
			return
		var checksum: Variant = entry.get("sha256")
		if not checksum is String or hex.search(checksum) == null:
			return
		var path := root_path.path_join("generations").path_join(generation).path_join("models").path_join(names[i])
		var model := FileAccess.open(path,FileAccess.READ)
		if model == null or model.get_length() > MAX_GLB_BYTES or model.get_length() != entry.get("bytes"):
			return
		model.close()
		if FileAccess.get_sha256(path) != checksum:
			return
		paths.append(path)
	projectile_start = source.item_count
	local_paths.append_array(paths)
	for title in ["Arrow","Cannonball","Bullet","Sniper Round","Rocket","Missile","Mortar Shell","Electrical Arc","Laser Beam","Railgun Projectile","Poison Projectile","Freezing Projectile","Road Spikes","Mechanical Trap"]:
		source.add_item("P5 · "+title)
	projectile_count = 14
	projectile_status = "P5 · " + revision.left(8)

func _read_environment_catalog() -> void:
	environment_count = 0
	mixed_index = -1
	environment_start = -1
	environment_status = "REF-04 not installed"
	var root_path := OS.get_environment("TOWER_ENVIRONMENT_ROOT")
	if root_path.is_empty():
		var home := OS.get_environment("HOME")
		if home.is_empty():
			return
		root_path = home.path_join("tower-build-cache/environment-catalog")
	var file := FileAccess.open(root_path.path_join("current.json"),FileAccess.READ)
	if file == null:
		return
	environment_status = "REF-04 catalog invalid"
	if file.get_length() > 262144:
		return
	var parsed: Variant = JSON.parse_string(file.get_as_text())
	file.close()
	if not parsed is Dictionary or parsed.get("schema") != 1:
		return
	var hex := RegEx.new()
	hex.compile("^[0-9a-f]{64}$")
	var sha := RegEx.new()
	sha.compile("^[0-9a-f]{40}$")
	var generation: Variant = parsed.get("generation")
	var revision: Variant = parsed.get("verified_revision")
	var entries: Variant = parsed.get("models")
	if not generation is String or hex.search(generation) == null or not revision is String or sha.search(revision) == null:
		return
	if not entries is Array or entries.size() != ENV_KINDS.size():
		return
	var paths: Array[String] = []
	var names: Array[String] = []
	for kind in ENV_KINDS:
		names.append("ref04_"+kind+".glb")
	for i in range(names.size()):
		var entry: Variant = entries[i]
		if not entry is Dictionary or entry.get("file") != names[i]:
			return
		var checksum: Variant = entry.get("sha256")
		if not checksum is String or hex.search(checksum) == null:
			return
		var path := root_path.path_join("generations").path_join(generation).path_join("models").path_join(names[i])
		var model := FileAccess.open(path,FileAccess.READ)
		if model == null or model.get_length() > MAX_GLB_BYTES or model.get_length() != entry.get("bytes"):
			return
		model.close()
		if FileAccess.get_sha256(path) != checksum:
			return
		paths.append(path)
	environment_start = source.item_count
	local_paths.append_array(paths)
	var labels := ["Mechanical scout","Grass tile","Path strip","Vegetation","Rock obstacle","Wood deposit","Stone deposit","Copper deposit","Iron deposit"]
	for label_text in labels:
		source.add_item("REF-04 · "+label_text)
	environment_count = ENV_KINDS.size()
	if reference_count == 2 and extraction_count == 2 and landmark_count == 2:
		mixed_index = source.item_count
		source.add_item("REF-04 · Mixed world review")
		local_paths.append("")
	environment_status = "REF-04 · " + revision.left(8)

func _is_environment() -> bool:
	return environment_start > 0 and source.selected >= environment_start and source.selected < environment_start+environment_count

func _read_evolution_catalog() -> void:
	evolution_count = 0
	evolution_start = -1
	evolution_status = "REF-05 not installed"
	var root_path := OS.get_environment("TOWER_EVOLUTION_ROOT")
	if root_path.is_empty():
		var home := OS.get_environment("HOME")
		if home.is_empty():
			return
		root_path = home.path_join("tower-build-cache/evolution-catalog")
	var file := FileAccess.open(root_path.path_join("current.json"),FileAccess.READ)
	if file == null:
		return
	evolution_status = "REF-05 catalog invalid"
	if file.get_length() > 262144:
		return
	var parsed: Variant = JSON.parse_string(file.get_as_text())
	file.close()
	if not parsed is Dictionary or parsed.get("schema") != 1:
		return
	var hex := RegEx.new()
	hex.compile("^[0-9a-f]{64}$")
	var sha := RegEx.new()
	sha.compile("^[0-9a-f]{40}$")
	var generation: Variant = parsed.get("generation")
	var revision: Variant = parsed.get("verified_revision")
	var entries: Variant = parsed.get("models")
	if not generation is String or hex.search(generation) == null or not revision is String or sha.search(revision) == null:
		return
	if not entries is Array or entries.size() != EVOLUTION_KINDS.size():
		return
	var paths: Array[String] = []
	var names: Array[String] = []
	for kind in EVOLUTION_KINDS:
		names.append("ref05_"+kind+".glb")
	for i in range(names.size()):
		var entry: Variant = entries[i]
		if not entry is Dictionary or entry.get("file") != names[i]:
			return
		var checksum: Variant = entry.get("sha256")
		if not checksum is String or hex.search(checksum) == null:
			return
		var path := root_path.path_join("generations").path_join(generation).path_join("models").path_join(names[i])
		var model := FileAccess.open(path,FileAccess.READ)
		if model == null or model.get_length() > MAX_GLB_BYTES or model.get_length() != entry.get("bytes"):
			return
		model.close()
		if FileAccess.get_sha256(path) != checksum:
			return
		paths.append(path)
	evolution_start = source.item_count
	local_paths.append_array(paths)
	var labels := ["Tower · Mechanical","Tower · Industrial","Lumber · Mechanical","Lumber · Industrial"]
	for label_text in labels:
		source.add_item("REF-05 · "+label_text)
	evolution_count = EVOLUTION_KINDS.size()
	evolution_status = "REF-05 · " + revision.left(8)

func _is_evolution() -> bool:
	return evolution_start > 0 and source.selected >= evolution_start and source.selected < evolution_start+evolution_count

func _world_add(parent: Node3D, source_index: int, position: Vector3, label_text: String) -> bool:
	var model := _load_glb(local_paths[source_index-1])
	if model == null:
		return false
	model.name = label_text
	parent.add_child(model)
	model.position = position
	if label_text.begins_with("Scout"):
		model.rotation.y = PI*0.5
	return true

func _build_world_review() -> Node3D:
	# Illustrative layout only: not an authored level or a settlement save.
	var stage := Node3D.new()
	stage.name = "REF04_MixedWorld"
	var templates: Array[Node3D] = []
	for offset in [1,2]:
		var tile := _load_glb(local_paths[environment_start+offset-1])
		if tile == null:
			for template in templates: template.free()
			stage.free()
			return null
		templates.append(tile)
	for z in range(-2,3):
		for x in range(-3,4):
			var tile := templates[1 if z==1 else 0].duplicate() as Node3D
			stage.add_child(tile)
			tile.position = Vector3(x,0,z)
			if z==1:
				tile.rotation.y = PI*0.5
	for template in templates: template.free()
	var layout: Array = [
		[landmark_start,Vector3(-1.5,.008,-.5),"HQ"],
		[landmark_start+1,Vector3(1,.008,-1),"Warehouse"],
		[extraction_start,Vector3(-3,.008,-2),"Lumber"],
		[environment_start+5,Vector3(-3,.008,-1),"WoodDeposit"],
		[extraction_start+1,Vector3(2,.008,-2),"Quarry"],
		[environment_start+6,Vector3(3,.008,-2),"StoneDeposit"],
		[environment_start+7,Vector3(3,.008,-1),"CopperDeposit"],
		[environment_start+8,Vector3(3,.008,0),"IronDeposit"],
		[reference_start,Vector3(0,.008,0),"Tower"],
		[environment_start,Vector3(-1,.008,1),"Scout"],
		[environment_start,Vector3(2,.008,1),"Scout2"],
		[environment_start+3,Vector3(-2,.008,2),"Vegetation"],
		[environment_start+4,Vector3(2,.008,2),"RockObstacle"]
	]
	for item in layout:
		if not _world_add(stage,int(item[0]),item[1],str(item[2])):
			stage.free()
			return null
	return stage

func _read_original_reference(root_path: String, current_generation: String) -> void:
	# Exact first review snapshot; never silently substitute another model.
	const ORIGINAL = "b55f5a37ea4299ee39523df98064973a24ca6edd83af791f4a5357f9a1b0757e"
	if current_generation == ORIGINAL:
		return
	var hashes := ["d55659cf3f53071ef7f69da080ad22d440ec351dc174bd532600b05f75d7095f","3557bc0a33ae351d7433caaafdbdd5c7a8e16928638850196b78d48e79cf85bb"]
	var names := ["ref01_starter_A.glb","ref01_starter_B.glb"]
	var paths: Array[String] = []
	for i in range(2):
		var path := root_path.path_join("generations").path_join(ORIGINAL).path_join("models").path_join(names[i])
		var file := FileAccess.open(path,FileAccess.READ)
		if file == null or file.get_length() < 20 or file.get_length() > MAX_GLB_BYTES:
			return
		file.close()
		if FileAccess.get_sha256(path) != hashes[i]:
			return
		paths.append(path)
	previous_reference_paths = paths

func _is_reference() -> bool:
	return reference_start > 0 and source.selected >= reference_start and source.selected < reference_start+reference_count

func _is_extraction() -> bool:
	return extraction_start > 0 and source.selected >= extraction_start and source.selected < extraction_start+extraction_count

func _is_landmark() -> bool:
	return landmark_start > 0 and source.selected >= landmark_start and source.selected < landmark_start+landmark_count

func _clear(view: Dictionary) -> void:
	var root: Node3D = view.root
	for child in root.get_children():
		root.remove_child(child)
		child.queue_free()
	view.moving = []
	view.actors = []
	view.effects = []
	view.players = []
	view.stats = {"meshes":0,"triangles":0,"surfaces":0,"materials":0,"bounds":null}
	
func _load_glb(path: String, bake_fps: float = 30.0) -> Node3D:
	var file := FileAccess.open(path,FileAccess.READ)
	if file == null or file.get_length() > MAX_GLB_BYTES or file.get_length() < 20:
		error_text = "GLB unavailable or exceeds 32 MiB."
		return null
	var bytes := file.get_buffer(file.get_length())
	file.close()
	# Only self-contained, trusted GLB 2.0 with one JSON chunk and no external URIs.
	if bytes.decode_u32(0) != 0x46546c67 or bytes.decode_u32(4) != 2 or bytes.decode_u32(8) != bytes.size():
		error_text = "Invalid GLB header."
		return null
	var chunk_size := bytes.decode_u32(12)
	if chunk_size < 2 or chunk_size > bytes.size()-20 or bytes.decode_u32(16) != 0x4e4f534a:
		error_text = "Invalid GLB JSON chunk."
		return null
	var data: Variant = JSON.parse_string(bytes.slice(20,20+chunk_size).get_string_from_utf8().strip_edges())
	if not data is Dictionary:
		error_text = "Invalid GLB JSON."
		return null
	for key in ["buffers","images"]:
		var entries: Variant = data.get(key,[])
		if not entries is Array:
			error_text = "Invalid GLB table."
			return null
		for item in entries:
			if not item is Dictionary or item.has("uri"):
				error_text = "External or data URI rejected; use embedded GLB."
				return null
	var nodes: Variant = data.get("nodes",[])
	if not nodes is Array or nodes.size() > 2000:
		error_text = "Model exceeds preview node limit."
		return null
	var doc := GLTFDocument.new()
	var state := GLTFState.new()
	if doc.append_from_buffer(bytes,"",state) != OK:
		error_text = "Godot GLB import failed."
		return null
	var scene: Node = doc.generate_scene(state,bake_fps)
	if not scene is Node3D:
		if scene != null:
			scene.free()
		error_text = "No 3D scene root."
		return null
	return scene as Node3D

func _rebuild() -> void:
	if rebuilding:
		return
	rebuilding = true
	if p11_mode:
		_rebuild_p11()
		rebuilding = false
		return
	imported = source.selected > 0
	var now_p8 := p8_start>0 and source.selected>=p8_start and source.selected<p8_start+p8_rows.size()
	var p8_pair := now_p8 and source.selected<p8_start+2
	active_p8 = now_p8
	active_p10 = p10_start>0 and source.selected>=p10_start and source.selected<p10_start+p10_rows.size()
	var p10_pair := active_p10 and source.selected<p10_start+2
	var p10_prior := _p10_previous_index()
	var p10_compare := active_p10 and (p10_pair or p10_prior>0)
	p8_previous.disabled = p8_start<=0 and p10_start<=0
	p8_next.disabled = p8_start<=0 and p10_start<=0
	var now_reference := _is_reference()
	var now_extraction := _is_extraction()
	var now_landmark := _is_landmark()
	var now_projectile := projectile_start>0 and source.selected>=projectile_start and source.selected<projectile_start+projectile_count
	var now_collectible := collectible_start>0 and source.selected>=collectible_start and source.selected<collectible_start+collectible_count
	var now_biome := biome_start>0 and source.selected>=biome_start and source.selected<biome_start+biome_count
	var now_infrastructure := infrastructure_start>0 and source.selected>=infrastructure_start and source.selected<infrastructure_start+infrastructure_count
	var now_civilization := civilization_start>0 and source.selected>=civilization_start and source.selected<civilization_start+civilization_count
	var now_civilization_hq := now_civilization and source.selected<civilization_start+3
	var now_boss := boss_start>0 and source.selected>=boss_start and source.selected<boss_start+boss_count
	var now_air_enemy := air_enemy_start>0 and source.selected>=air_enemy_start and source.selected<air_enemy_start+air_enemy_count
	var now_ground_enemy := ground_enemy_start>0 and source.selected>=ground_enemy_start and source.selected<ground_enemy_start+ground_enemy_count
	var now_tower_expansion := tower_expansion_start>0 and source.selected>=tower_expansion_start and source.selected<tower_expansion_start+tower_expansion_count
	var now_deposit := deposit_start>0 and source.selected>=deposit_start and source.selected<deposit_start+deposit_count
	var now_settlement_expansion := settlement_expansion_start>0 and source.selected>=settlement_expansion_start and source.selected<settlement_expansion_start+settlement_expansion_count
	var now_playtest := playtest_start>0 and source.selected>=playtest_start and source.selected<playtest_start+playtest_count
	var now_combat := combat_start>0 and source.selected>=combat_start and source.selected<combat_start+combat_count
	var now_civic := civic_start>0 and source.selected>=civic_start and source.selected<civic_start+civic_count
	var now_environment := _is_environment()
	var now_evolution := _is_evolution()
	var now_mixed := mixed_index > 0 and source.selected == mixed_index
	if active_reference != now_reference or active_extraction != now_extraction or active_landmark != now_landmark or active_environment != now_environment or active_mixed != now_mixed or active_evolution != now_evolution or active_civic != now_civic or active_combat != now_combat or active_playtest != now_playtest or active_settlement_expansion != now_settlement_expansion or active_deposit != now_deposit or active_tower_expansion != now_tower_expansion or active_ground_enemy != now_ground_enemy or active_air_enemy != now_air_enemy or active_boss != now_boss or active_civilization != now_civilization or active_civilization_hq != now_civilization_hq or active_infrastructure != now_infrastructure or active_biome != now_biome or active_collectible != now_collectible or active_projectile != now_projectile:
		zoom = 10.5 if now_mixed else (4.6 if now_landmark or now_civic or now_boss or now_civilization_hq else (2.4 if now_reference or now_extraction or now_environment or now_evolution or now_combat or now_playtest or now_settlement_expansion or now_deposit or now_tower_expansion or now_ground_enemy or now_air_enemy or now_civilization or now_infrastructure or now_biome or now_collectible or now_projectile else 6.5))
	active_evolution = now_evolution
	active_environment = now_environment
	active_mixed = now_mixed
	active_reference = now_reference
	active_extraction = now_extraction
	active_projectile = now_projectile
	active_collectible = now_collectible
	active_biome = now_biome
	active_infrastructure = now_infrastructure
	active_civilization = now_civilization
	active_civilization_hq = now_civilization_hq
	active_boss = now_boss
	active_air_enemy = now_air_enemy
	active_ground_enemy = now_ground_enemy
	active_tower_expansion = now_tower_expansion
	active_deposit = now_deposit
	active_settlement_expansion = now_settlement_expansion
	active_playtest = now_playtest
	active_combat = now_combat
	active_civic = now_civic
	active_landmark = now_landmark
	compare_previous.visible = active_reference or p10_pair
	compare_previous.text = "Compare with P8 revision" if p10_pair else "Compare with original V1"
	compare_previous.disabled = p10_prior<=0 if p10_pair else (not active_reference or previous_reference_paths.size() != 2)
	if compare_previous.disabled:
		compare_previous.set_pressed_no_signal(false)
	time = 0.0
	error_text = ""
	pane_b.visible = comparison.button_pressed and (p10_compare or p8_pair or active_reference or active_extraction or active_landmark or active_evolution or (not imported and stress.selected == 0))
	view_b.viewport.render_target_update_mode = SubViewport.UPDATE_ALWAYS if pane_b.visible else SubViewport.UPDATE_DISABLED
	for opt in [family,style,technology,lod,stress,compare_style]:
		opt.disabled = imported
	comparison.disabled = not p10_compare and not p8_pair and not active_reference and not active_extraction and not active_landmark and not active_evolution and (imported or stress.selected != 0)
	compare_style.disabled = imported or not pane_b.visible
	_clear(view_a)
	_clear(view_b)
	if imported:
		var model := _build_world_review() if active_mixed else _load_glb(local_paths[source.selected-1])
		if model != null:
			view_a.root.add_child(model)
			_collect(view_a,model)
		caption_a.text = source.get_item_text(source.selected)
		if p10_compare and pane_b.visible:
			var other := p10_prior
			if p10_pair and (not compare_previous.button_pressed or p10_prior<=0):
				other = p10_start+(1 if source.selected==p10_start else 0)
			if other>0:
				var second := _load_glb(local_paths[other-1])
				if second != null:
					view_b.root.add_child(second)
					_collect(view_b,second)
				caption_b.text = source.get_item_text(other)
		elif p8_pair and pane_b.visible:
			var other := p8_start + (1 if source.selected==p8_start else 0)
			var second := _load_glb(local_paths[other-1])
			if second != null:
				view_b.root.add_child(second)
				_collect(view_b,second)
			caption_b.text = source.get_item_text(other)
		elif active_reference and pane_b.visible:
			var other := reference_start + (1 if source.selected == reference_start else 0)
			var path := local_paths[other-1]
			var comparison_title := source.get_item_text(other)
			if compare_previous.button_pressed and previous_reference_paths.size() == 2:
				path = previous_reference_paths[source.selected-reference_start]
				comparison_title = "Original V1 · " + ("A" if source.selected == reference_start else "B")
			var second := _load_glb(path)
			if second != null:
				view_b.root.add_child(second)
				_collect(view_b,second)
			caption_b.text = comparison_title
		elif active_extraction and pane_b.visible:
			var other := extraction_start + (1 if source.selected == extraction_start else 0)
			var second := _load_glb(local_paths[other-1])
			if second != null:
				view_b.root.add_child(second)
				_collect(view_b,second)
			caption_b.text = source.get_item_text(other)
		elif active_landmark and pane_b.visible:
			var other := landmark_start + (1 if source.selected == landmark_start else 0)
			var second := _load_glb(local_paths[other-1])
			if second != null:
				view_b.root.add_child(second)
				_collect(view_b,second)
			caption_b.text = source.get_item_text(other)
		elif active_evolution and pane_b.visible:
			var offset := source.selected-evolution_start
			var other := evolution_start+offset-1 if offset%2==1 else (reference_start if offset==0 else extraction_start)
			if other<=0:
				other=evolution_start+offset+1
			var second := _load_glb(local_paths[other-1])
			if second!=null:
				view_b.root.add_child(second)
				_collect(view_b,second)
			caption_b.text=source.get_item_text(other)
	else:
		_build_concepts(view_a,style.selected)
		caption_a.text = Concepts.STYLES[style.selected]
		if pane_b.visible:
			_build_concepts(view_b,compare_style.selected)
		caption_b.text = Concepts.STYLES[compare_style.selected]
	clip.clear()
	clip.add_item("None")
	if imported:
		var names: Array[String] = []
		for player in view_a.players:
			for anim in player.get_animation_list():
				if anim != "RESET" and not names.has(anim):
					names.append(anim)
		names.sort()
		for anim in names:
			clip.add_item(anim)
		if names.size() > 0:
			clip.select(names.find("Idle")+1 if names.has("Idle") else 1)
	clip.disabled = active_extraction or not imported or clip.item_count <= 1
	_update_actions()
	_apply_clips()
	if p11_mode or active_p8 or active_p10:
		_fit_model()
	_update_cameras()
	_update_info()
	rebuilding = false

func _rebuild_p11() -> void:
	imported = source.selected > 0 and source.selected <= p11_rows.size()
	error_text = ""
	time = 0.0
	pane_b.hide()
	view_b.viewport.render_target_update_mode = SubViewport.UPDATE_DISABLED
	_clear(view_a)
	_clear(view_b)
	p8_previous.disabled = p11_rows.size()<2
	p8_next.disabled = p11_rows.size()<2
	clip.clear()
	clip.add_item("None / rest pose")
	caption_a.text = "No P11 model selected"
	if imported:
		var row: Dictionary = p11_rows[source.selected-1]
		var model := _load_glb(row["path"],float(row.get("bake_fps",30)))
		if model != null:
			view_a.root.add_child(model)
			_collect(view_a,model)
			caption_a.text = row["title"]
			var names: Array[String] = []
			for player in view_a.players:
				for anim in player.get_animation_list():
					if anim!="RESET" and not names.has(anim):
						names.append(anim)
			names.sort()
			var expected: Array = row["clips"].duplicate()
			expected.sort()
			if names!=expected:
				error_text = "Imported clip roster differs from validated catalog."
				_clear(view_a)
			else:
				for anim in names:
					clip.add_item(anim)
				if not names.is_empty():
					clip.select(names.find("Idle")+1 if names.has("Idle") else 1)
	clip.disabled = clip.item_count<=1
	animation_hint.text = "Authored clips • candidate review only" if imported else "Waiting for validated P11 asset intake. Legacy models are hidden."
	_apply_clips()
	_fit_model()
	_update_cameras()
	_update_info()

func _submit_smoke() -> void:
	# Exercise actual dialog worker, without a real display/file picker.
	submit_dialog.model_path=OS.get_environment("RS_SUBMIT_SMOKE_GLB")
	submit_dialog.original_path=OS.get_environment("RS_SUBMIT_SMOKE_ORIGINAL")
	submit_dialog.family.select(1)
	submit_dialog._submit()
	var deadline := Time.get_ticks_msec()+200000
	while submit_dialog.worker!=null and Time.get_ticks_msec()<deadline:
		await get_tree().create_timer(0.05).timeout
	if submit_dialog.worker!=null or not candidate_mode or p11_rows.size()!=1:
		push_error("Submission dialog failed: "+submit_dialog.message_label.text)
		get_tree().quit(1)
		return
	print("RS_SUBMIT_DIALOG_OK count=1")
	_p11_smoke()

func _p11_smoke() -> void:
	var expect := 4 if rig_correction_mode else OS.get_environment("P11_EXPECT_COUNT").to_int()
	if not p11_mode or source.item_count!=expect+1 or p11_rows.size()!=expect or not p8_rows.is_empty() or not p10_rows.is_empty() or p8_start!=-1 or p10_start!=-1:
		push_error("P11 default catalog isolation failed")
		get_tree().quit(1)
		return
	if expect==0:
		if view_a.stats.meshes!=0 or imported or not clip.disabled or pane_b.visible:
			push_error("P11 empty state shows legacy assets")
			get_tree().quit(1)
			return
	else:
		for i in range(1,source.item_count):
			source.select(i)
			_rebuild()
			if view_a.stats.meshes<1 or not error_text.is_empty() or pane_b.visible:
				push_error("P11 asset preview failed")
				get_tree().quit(1)
				return
			if rig_correction_mode:
				var row: Dictionary = p11_rows[i-1]
				var expected_duration := 16.0/30.0 if row["id"]=="scout-timing" else 32.0/30.0
				var found := false
				for player in view_a.players:
					if player.has_animation("Move"):
						found = true
						if absf(player.get_animation("Move").length-expected_duration)>0.001:
							push_error("Rig comparison duration mismatch")
							get_tree().quit(1)
							return
				if not found:
					push_error("Rig comparison Move missing")
					get_tree().quit(1)
					return
			if pilot_mode:
				var row: Dictionary = p11_rows[i-1]
				var receipt: Dictionary = row["validation"]
				var expected_attack := float(receipt["native"]["clips"]["Attack"]["duration_seconds"])
				var found_attack := false
				for player in view_a.players:
					if player.has_animation("Attack"):
						found_attack=true
						if absf(player.get_animation("Attack").length-expected_attack)>0.001:
							push_error("Pilot attack duration mismatch")
							get_tree().quit(1)
							return
				if not found_attack or not receipt.has("pilot_comparison"):
					push_error("Pilot receipt or Attack missing")
					get_tree().quit(1)
					return
			for j in range(1,clip.item_count):
				clip.select(j)
				_apply_clips()
				for player in view_a.players:
					if player.has_animation(clip.get_item_text(j)) and player.current_animation!=clip.get_item_text(j):
						push_error("P11 clip selection failed")
						get_tree().quit(1)
						return
				_replay_action()
				_toggle_pause()
				_toggle_pause()
		_refresh_files()
		if not imported or view_a.stats.meshes<1:
			push_error("P11 refresh failed")
			get_tree().quit(1)
			return
	print("STUDIO_P11_OK count=",expect," legacy_hidden=true")
	get_tree().quit(0)

func _build_concepts(view: Dictionary, candidate: int) -> void:
	var maker := Concepts.new()
	var model: Node3D = maker.build(_family_id(),candidate,technology.selected,lod.selected)
	var count: int = [1,25,100][stress.selected]
	var cols := int(sqrt(float(count)))
	for i in range(count):
		var instance: Node3D = model if i == 0 else model.duplicate() as Node3D
		view.root.add_child(instance)
		instance.position = Vector3((i % cols - (cols-1)*0.5)*3.3,0,(int(i/cols) - (cols-1)*0.5)*3.3)
		_collect(view,instance)
		view.actors.append(instance)
		if count == 1 and _family_id() in [0,2,3,5]:
			_add_effect(view,instance)

func _collect(view: Dictionary, node: Node) -> void:
	var stack: Array[Node] = [node]
	var material_ids: Dictionary = {}
	while not stack.is_empty():
		var current: Node = stack.pop_back()
		if current is Camera3D or current is Light3D:
			# Imported asset lights and cameras must not control the studio.
			current.queue_free()
			continue
		if current is AnimationPlayer:
			view.players.append(current)
		if not imported and current is Node3D and current.name == "Moving":
			view.moving.append(current)
		if current is MeshInstance3D and current.mesh != null:
			var mesh: Mesh = current.mesh
			view.stats.meshes += 1
			view.stats.surfaces += mesh.get_surface_count()
			var bounds: AABB = current.global_transform * current.get_aabb()
			if view.stats.bounds == null:
				view.stats.bounds = bounds
			else:
				var previous: AABB = view.stats.bounds
				view.stats.bounds = previous.merge(bounds)
			for j in range(mesh.get_surface_count()):
				var arr := mesh.surface_get_arrays(j)
				if arr.size() > Mesh.ARRAY_INDEX and arr[Mesh.ARRAY_VERTEX] != null:
					var indices: Variant = arr[Mesh.ARRAY_INDEX]
					var vertices: Variant = arr[Mesh.ARRAY_VERTEX]
					var elements: int = indices.size() if indices != null and indices.size() > 0 else vertices.size()
					if mesh is PrimitiveMesh or (mesh is ArrayMesh and mesh.surface_get_primitive_type(j) == Mesh.PRIMITIVE_TRIANGLES):
						view.stats.triangles += int(elements / 3)
				var material: Material = current.get_active_material(j)
				if material != null:
					if imported and material is BaseMaterial3D:
						material.texture_filter = BaseMaterial3D.TEXTURE_FILTER_LINEAR_WITH_MIPMAPS_ANISOTROPIC
					material_ids[material.get_instance_id()] = true
		for child in current.get_children():
			stack.append(child)
	view.stats.materials = maxi(view.stats.materials,material_ids.size())

func _update_cameras() -> void:
	if view_a.is_empty():
		return
	var size: float = zoom
	if not imported and stress.selected > 0:
		size *= 3.0 if stress.selected == 1 else 5.5
	for view in [view_a,view_b]:
		var camera: Camera3D = view.camera
		var target := Vector3(0,0.65 if active_mixed else (0.13 if active_projectile else 0.23 if active_collectible else 0.30 if active_biome else 0.40 if active_infrastructure else 1.25 if active_civilization_hq else 0.64 if active_civilization else 0.72 if active_boss else 0.43 if active_ground_enemy or active_air_enemy else 0.25 if active_deposit else 0.4 if active_environment else (0.46 if active_extraction else (0.64 if active_reference or active_evolution or active_combat or active_playtest or active_settlement_expansion or active_tower_expansion else 1.1))),0)
		if (p11_mode or active_p8 or active_p10) and view.stats.bounds != null:
			var bounds: AABB = view.stats.bounds
			target = bounds.get_center()
		var pitch := deg_to_rad(elevation)
		var azimuth := deg_to_rad(yaw)
		camera.position = target + Vector3(sin(azimuth)*cos(pitch),sin(pitch),cos(azimuth)*cos(pitch)*(-1.0 if p11_mode or active_p10 or active_p8 or active_reference or active_extraction or active_landmark or active_environment or active_mixed or active_evolution or active_civic or active_combat or active_playtest or active_settlement_expansion or active_deposit or active_tower_expansion or active_ground_enemy or active_air_enemy or active_boss or active_civilization or active_infrastructure or active_biome or active_collectible or active_projectile else 1.0))*65.0
		camera.look_at(target,Vector3.UP)
		camera.current = true
		camera.size = size
		var sun: DirectionalLight3D = view.sun
		var env: WorldEnvironment = view.env
		sun.light_color = [Color("fff7ea"),Color("f5f7ff"),Color("ffbc91")][lighting.selected]
		sun.light_energy = [0.95,0.78,0.65][lighting.selected]
		env.environment.ambient_light_energy = [0.58,0.72,0.48][lighting.selected]
		sun.shadow_enabled = shadow.button_pressed
		view.floor.visible = ground.button_pressed
		view.floor.position.y = -0.075 if active_mixed or active_environment else -0.06

func _set_zoom(value: float) -> void:
	zoom = clampf(value,0.25 if p11_mode else 2.0,24.0)
	_update_cameras()

func _reset_camera() -> void:
	yaw = 15.0
	elevation = 60.0
	camera_angle.select(1)
	orbit.set_pressed_no_signal(false)
	if p11_mode or active_p8 or active_p10:
		_fit_model()
		return
	_set_zoom(10.5 if active_mixed else (4.6 if active_landmark or active_civic or active_boss or active_civilization_hq else (2.4 if active_reference or active_extraction or active_environment or active_evolution or active_combat or active_playtest or active_settlement_expansion or active_deposit or active_tower_expansion or active_ground_enemy or active_air_enemy or active_civilization or active_infrastructure or active_biome or active_collectible or active_projectile else 6.5)))

func _viewport_input(event: InputEvent) -> void:
	if event is InputEventMouseButton and event.pressed:
		if event.button_index == MOUSE_BUTTON_WHEEL_UP:
			_set_zoom(zoom/1.12)
		elif event.button_index == MOUSE_BUTTON_WHEEL_DOWN:
			_set_zoom(zoom*1.12)
	if event is InputEventMouseMotion and orbit.button_pressed and (event.button_mask & MOUSE_BUTTON_MASK_RIGHT) != 0:
		yaw += event.relative.x*0.35
		_update_cameras()

# No global joypad shortcuts or polled axes. Steam Input may map triggers to mouse clicks.
# All controller actions go through ordinary focused GUI controls, never camera shortcuts.
func _rotate(amount: float) -> void:
	yaw = fposmod(yaw+amount,360.0)
	_update_cameras()

func _fit_model() -> void:
	if view_a.stats.bounds != null:
		var bounds: AABB = view_a.stats.bounds
		var scale := maxf(bounds.size.x,maxf(bounds.size.y,bounds.size.z))
		if (p11_mode or active_p8 or active_p10) and pane_b.visible and view_b.stats.bounds != null:
			var other: AABB = view_b.stats.bounds
			scale = maxf(scale,maxf(other.size.x,maxf(other.size.y,other.size.z)))
		if not imported and stress.selected > 0:
			scale /= 3.0 if stress.selected == 1 else 5.5
		_set_zoom(scale*1.9)

func _family_id() -> int:
	return family_ids[family.selected] if family.selected >= 0 and family.selected < family_ids.size() else 0

func _filter_families(query: String) -> void:
	var old := _family_id()
	family.clear()
	family_ids.clear()
	for i in range(Concepts.FAMILIES.size()):
		if query.strip_edges().is_empty() or str(Concepts.FAMILIES[i]).to_lower().contains(query.to_lower().strip_edges()):
			family_ids.append(i)
			family.add_item(Concepts.FAMILIES[i])
	if family_ids.is_empty():
		family.add_item("No matches (tower shown)")
		family_ids.append(0)
	family.select(maxi(0,family_ids.find(old)))
	_rebuild()

func _update_actions() -> void:
	var previous := action.get_item_text(action.selected) if action.selected >= 0 else "Idle"
	action.clear()
	var choices: Array = ["Idle"]
	if active_extraction:
		choices = ["Idle","Work","Blocked"]
	elif not imported:
		match _family_id():
			0: choices = ["Idle","Aim","Attack"]
			1,4: choices = ["Idle","Upgrade preview"]
			2,3: choices = ["Idle","Work","Blocked"]
			5: choices = ["Idle","Move","Attack","Hit","Defeat"]
			6: choices = ["Idle","Collect"]
	for choice in choices:
		action.add_item(choice)
	action.select(maxi(0,choices.find(previous)))
	action.disabled = imported and not active_extraction
	animation_hint.text = "Idle / Work / Blocked: authored visual loops." if active_extraction else ("Use the imported clip selector." if imported else "Concept action preview only. No gameplay simulation.")

func _toggle_pause() -> void:
	speed.select(1 if speed.selected == 0 else 0)
	_apply_clips()

func _replay_action() -> void:
	time = 0.0
	if active_extraction:
		_apply_extraction_state(true)
		return
	for player in view_a.players + view_b.players:
		if imported and clip.selected > 0:
			var chosen := clip.get_item_text(clip.selected)
			if player.has_animation(chosen):
				player.stop()
				player.play(chosen)
				player.seek(0.0,true)
	_pose_concepts()

func _add_effect(view: Dictionary, actor: Node3D) -> void:
	var marker := MeshInstance3D.new()
	var mesh := SphereMesh.new()
	mesh.radius = 0.085
	mesh.height = 0.17
	mesh.radial_segments = 8
	mesh.rings = 4
	marker.mesh = mesh
	var mat := StandardMaterial3D.new()
	mat.albedo_color = Color("ffcb65")
	mat.shading_mode = BaseMaterial3D.SHADING_MODE_UNSHADED
	marker.material_override = mat
	actor.add_child(marker)
	marker.visible = false
	view.effects.append(marker)

func _pose_concepts() -> void:
	if p11_mode or imported or action == null or action.selected < 0:
		return
	var mode := action.get_item_text(action.selected)
	var phase := fposmod(time,1.6)/1.6
	for view in [view_a,view_b]:
		for moving in view.moving:
			moving.rotation = Vector3.ZERO
			if _family_id() == 0:
				if mode == "Aim":
					moving.rotation.y = sin(time*1.8)*0.9
				elif mode == "Attack":
					moving.rotation.x = -0.16 * exp(-phase*15.0)
			elif mode == "Work":
				moving.rotation.z = time*3.5
			elif mode == "Blocked":
				moving.rotation.z = sin(time*12.0)*0.045
		for actor in view.actors:
			actor.rotation = Vector3.ZERO
			actor.scale = Vector3.ONE
			match mode:
				"Move": actor.rotation.y = sin(time*2.0)*0.22
				"Hit": actor.rotation.z = sin(phase*TAU*3.0)*0.14*(1.0-phase)
				"Defeat": actor.rotation.z = minf(time/0.8,1.0)*1.2
				"Collect": actor.scale = Vector3.ONE*(1.0+0.08*sin(time*4.0))
				"Upgrade preview": actor.scale = Vector3.ONE*(1.0+0.035*sin(time*3.0))
		for marker in view.effects:
			marker.visible = false
			if mode == "Attack" and phase < 0.65:
				marker.visible = true
				marker.position = Vector3(0,2.45 if _family_id()==0 else 0.65,-0.8-phase*5.0)
			elif mode == "Work":
				marker.visible = true
				marker.position = Vector3(sin(time*3.0)*0.4,0.45+0.2*sin(time*6.0),0.85)
	
func _rate() -> float:
	return [0.0,1.0,2.0,4.0][speed.selected]

func _apply_extraction_state(restart: bool = false) -> void:
	var mode := action.get_item_text(action.selected)
	for player in view_a.players + view_b.players:
		if not player.has_animation("Work"):
			continue
		if player.has_animation(mode):
			player.get_animation(mode).loop_mode = Animation.LOOP_LINEAR
			player.speed_scale = _rate()
			if restart or player.current_animation != mode or not player.is_playing():
				player.play(mode)
				player.seek(0.0,true)
			continue
		# Backward compatibility for first-generation Work-only extraction GLBs.
		var animation: Animation = player.get_animation("Work")
		animation.loop_mode = Animation.LOOP_LINEAR
		if mode == "Work":
			player.speed_scale = _rate()
			if restart or not player.is_playing():
				player.play("Work")
				player.seek(0.0,true)
		else:
			player.play("Work")
			player.seek(animation.length*0.25 if mode == "Blocked" else 0.0,true)
			player.pause()

func _apply_clips() -> void:
	if active_extraction:
		_apply_extraction_state()
		return
	if clip == null:
		return
	for player in view_a.players + view_b.players:
		player.speed_scale = _rate()
		if clip.selected <= 0:
			player.stop()
		else:
			var name_selected := clip.get_item_text(clip.selected)
			if player.has_animation(name_selected):
				if name_selected.to_lower() in ["work","idle","blocked","move"]:
					player.get_animation(name_selected).loop_mode = Animation.LOOP_LINEAR
				if player.current_animation != name_selected:
					player.play(name_selected)

func _process(delta: float) -> void:
	if style == null or rebuilding or view_a.is_empty():
		return
	var rate := _rate()
	time += delta*rate
	_pose_concepts()
	elapsed += delta
	if elapsed >= 0.5:
		elapsed = 0.0
		_update_info()

func _summary(view: Dictionary) -> String:
	var s: Dictionary = view.stats
	var extent := "—"
	if s.bounds != null:
		var bounds: AABB = s.bounds
		extent = "%.2f × %.2f × %.2f m" % [bounds.size.x,bounds.size.y,bounds.size.z]
	return "%s meshes  /  %s tris\n%s surfaces  /  ~%s materials\nBounds: %s" % [s.meshes,s.triangles,s.surfaces,s.materials,extent]

func _update_info() -> void:
	info.text = "PRIMARY\n"+_summary(view_a)
	if pane_b.visible:
		info.text += "\n\nCOMPARISON\n"+_summary(view_b)
	info.text += "\n\nFPS: %d\nFrame avg: %.1f ms\nZoom: %.1f m" % [Engine.get_frames_per_second(),1000.0/maxf(1,Engine.get_frames_per_second()),zoom]
	if p11_mode:
		if (candidate_mode or pilot_mode) and source.selected>0 and source.selected<=p11_rows.size():
			var row: Dictionary = p11_rows[source.selected-1]
			var receipt: Dictionary = row["validation"]
			info.text += "\n\nVALIDATED PREVIEW\n%s / %d FPS\n%s" % [String(receipt.get("family","")),int(row["bake_fps"]),String(receipt["sha256"]).left(12)]
			for name in row["clips"]:
				info.text += "\n%s: %.3f s" % [name,float(receipt["native"]["clips"][name]["duration_seconds"])]
		status.text = error_text if not error_text.is_empty() else p11_status+"  |  No live game integration"
		return
	status.text = error_text if not error_text.is_empty() else (("GLB preview • no game integration" if imported else "EXPLORATORY 3D CONCEPTS • not approved art") + "  |  " + catalog_status + "  |  " + reference_status + "  |  " + extraction_status + "  |  " + landmark_status + "  |  " + environment_status + "  |  " + evolution_status + "  |  " + civic_status + "  |  " + combat_status + "  |  " + playtest_status + "  |  " + p8_status + "  |  " + p10_status)

func _export_report() -> void:
	var data := {"schema":1,"kind":"asset-studio-preview","source":source.get_item_text(source.selected),"family":_family_id(),"action":action.get_item_text(action.selected),"lighting":lighting.selected,"style":style.selected,"comparison":compare_style.selected if pane_b.visible else -1,"tech_vocabulary":technology.selected,"lod":lod.selected,"stress":stress.selected,"camera":{"zoom":zoom,"yaw":yaw,"elevation":elevation},"fps":Engine.get_frames_per_second(),"primary":_summary(view_a),"secondary":_summary(view_b) if pane_b.visible else "","engine":Engine.get_version_info().get("string","unknown"),"error":error_text}
	if p11_mode and (candidate_mode or pilot_mode) and source.selected>0 and source.selected<=p11_rows.size():
		var row: Dictionary = p11_rows[source.selected-1]
		data["validation"]=row["validation"]
		data["family"]=row["validation"]["family"]
	var path := REPORT_DIR.path_join("report_%s.json" % str(Time.get_ticks_msec()))
	var file := FileAccess.open(path,FileAccess.WRITE)
	if file == null:
		error_text = "Report could not be written."
	else:
		file.store_string(JSON.stringify(data,"  "))
		file.close()
		error_text = "Saved: "+ProjectSettings.globalize_path(path)
	_update_info()

func _screenshot() -> void:
	if busy or DisplayServer.get_name() == "headless":
		return
	busy = true
	await RenderingServer.frame_post_draw
	var image := get_viewport().get_texture().get_image()
	var path := REPORT_DIR.path_join("preview_%s.png" % str(Time.get_ticks_msec()))
	var result := image.save_png(path)
	error_text = ("Saved: "+ProjectSettings.globalize_path(path)) if result == OK else "Screenshot failed."
	busy = false
	_update_info()

func _smoke() -> void:
	# Exercise all concept families/styles/technology/LOD and comparison/stress paths.
	var checks := 0
	for f in range(Concepts.FAMILIES.size()):
		for s in range(Concepts.STYLES.size()):
			for t in range(Concepts.TECH.size()):
				for l in range(3):
					var model: Node3D = Concepts.new().build(f,s,t,l)
					if model.get_child_count() == 0:
						push_error("Empty concept")
						model.free()
						get_tree().quit(1)
						return
					model.free()
					checks += 1
	comparison.set_pressed_no_signal(true)
	_rebuild()
	if not pane_b.visible or view_b.root.get_child_count() != 1:
		push_error("Comparison failed")
		get_tree().quit(1)
		return
	stress.select(1)
	_rebuild()
	if view_a.root.get_child_count() != 25 or pane_b.visible:
		push_error("Stress failed")
		get_tree().quit(1)
		return
	stress.select(0)
	family.select(0)
	_rebuild()
	action.select(2)
	time = 0.2
	_pose_concepts()
	if view_a.effects.is_empty() or not view_a.effects[0].visible:
		push_error("Attack preview failed")
		get_tree().quit(1)
		return
	var original_zoom := zoom
	var trigger := InputEventJoypadMotion.new()
	trigger.axis = JOY_AXIS_TRIGGER_RIGHT
	trigger.axis_value = 1.0
	Input.parse_input_event(trigger)
	_process(0.016)
	if zoom != original_zoom:
		push_error("Trigger must not zoom")
		get_tree().quit(1)
		return
	_filter_families("wood extraction")
	if _family_id() != 2 or action.item_count != 3:
		push_error("Family filter/action menu failed")
		get_tree().quit(1)
		return
	action.select(1)
	time = 0.5
	_pose_concepts()
	if view_a.moving.is_empty() or absf(view_a.moving[0].rotation.z) < 0.1 or not view_a.effects[0].visible:
		push_error("Work preview failed")
		get_tree().quit(1)
		return
	action.select(0)
	_pose_concepts()
	if absf(view_a.moving[0].rotation.z) > 0.001 or view_a.effects[0].visible:
		push_error("Idle reset failed")
		get_tree().quit(1)
		return
	if "--studio-catalog-smoke" in OS.get_cmdline_user_args():
		if catalog_count != 16:
			push_error("Generated catalog unavailable")
			get_tree().quit(1)
			return
		source.select(1)
		_rebuild()
		if not imported or view_a.stats.meshes < 1 or clip.item_count < 2:
			push_error("Studio generated model import failed")
			get_tree().quit(1)
			return
		print("STUDIO_CATALOG_OK count=",catalog_count)
	if "--studio-reference-smoke" in OS.get_cmdline_user_args():
		if reference_count != 2 or reference_start <= 0:
			push_error("REF-01 catalog unavailable")
			get_tree().quit(1)
			return
		source.select(reference_start)
		comparison.set_pressed_no_signal(true)
		_rebuild()
		if not active_reference or not pane_b.visible or view_a.stats.meshes < 1 or view_b.stats.meshes < 1 or clip.item_count < 2:
			push_error("REF-01 comparison failed")
			get_tree().quit(1)
			return
		source.select(reference_start+1)
		_rebuild()
		if not pane_b.visible or view_a.stats.meshes < 1 or view_b.stats.meshes < 1:
			push_error("REF-01 reverse comparison failed")
			get_tree().quit(1)
			return
		if previous_reference_paths.size() == 2:
			compare_previous.set_pressed_no_signal(true)
			_rebuild()
			if not pane_b.visible or view_b.stats.meshes < 1 or not caption_b.text.begins_with("Original V1"):
				push_error("REF-01 original comparison failed")
				get_tree().quit(1)
				return
			print("STUDIO_ORIGINAL_COMPARISON_OK")
		elif "--studio-original-smoke" in OS.get_cmdline_user_args():
			push_error("Expected original REF-01 snapshot")
			get_tree().quit(1)
			return
		print("STUDIO_REFERENCE_OK count=2")
	if "--studio-extraction-smoke" in OS.get_cmdline_user_args():
		if extraction_count != 2 or extraction_start <= 0:
			push_error("REF-02 catalog unavailable")
			get_tree().quit(1)
			return
		source.select(extraction_start)
		comparison.set_pressed_no_signal(true)
		_rebuild()
		if not active_extraction or not pane_b.visible or view_a.stats.meshes < 1 or view_b.stats.meshes < 1 or action.item_count != 3:
			push_error("REF-02 comparison failed")
			get_tree().quit(1)
			return
		for state_index in range(3):
			action.select(state_index)
			_replay_action()
			var mode := action.get_item_text(state_index)
			for player in view_a.players + view_b.players:
				if not player.has_animation(mode) or not player.is_playing() or player.current_animation != mode or player.get_animation(mode).loop_mode != Animation.LOOP_LINEAR:
					push_error("REF-02 authored state failed: "+mode)
					get_tree().quit(1)
					return
				player.advance(0.33)
				if player.current_animation_position < 0.1:
					push_error("REF-02 state does not advance: "+mode)
					get_tree().quit(1)
					return
		action.select(0)
		_replay_action()
		print("STUDIO_EXTRACTION_AUTHORED_LOOPS_OK")
		source.select(extraction_start+1)
		_rebuild()
		if not active_extraction or not pane_b.visible or view_a.stats.meshes < 1 or view_b.stats.meshes < 1:
			push_error("REF-02 reverse comparison failed")
			get_tree().quit(1)
			return
		print("STUDIO_EXTRACTION_OK count=2 states=3")
	if "--studio-landmark-smoke" in OS.get_cmdline_user_args():
		if landmark_count != 2 or landmark_start <= 0:
			push_error("REF-03 catalog unavailable")
			get_tree().quit(1)
			return
		for i in range(2):
			source.select(landmark_start+i)
			comparison.set_pressed_no_signal(true)
			_rebuild()
			if not active_landmark or not pane_b.visible or view_a.stats.meshes < 1 or view_b.stats.meshes < 1:
				push_error("REF-03 comparison failed")
				get_tree().quit(1)
				return
			for player in view_a.players + view_b.players:
				if not player.has_animation("Idle") or not player.is_playing() or player.current_animation != "Idle":
					push_error("REF-03 idle missing")
					get_tree().quit(1)
					return
				player.advance(0.33)
				if player.current_animation_position < 0.1:
					push_error("REF-03 idle does not advance")
					get_tree().quit(1)
					return
		print("STUDIO_LANDMARK_OK count=2")
	if "--studio-environment-smoke" in OS.get_cmdline_user_args():
		if environment_count != 9 or environment_start <= 0:
			push_error("REF-04 catalog unavailable")
			get_tree().quit(1)
			return
		for i in range(environment_count):
			source.select(environment_start+i)
			_rebuild()
			if not active_environment or view_a.stats.meshes<1:
				push_error("REF-04 model failed "+str(i))
				get_tree().quit(1)
				return
			if i==0:
				for player in view_a.players:
					if not player.has_animation("Idle") or not player.has_animation("Move") or not player.is_playing():
						push_error("REF-04 scout animation unavailable")
						get_tree().quit(1)
						return
		if mixed_index<=0:
			push_error("REF-04 mixed world prerequisites unavailable")
			get_tree().quit(1)
			return
		source.select(mixed_index)
		_rebuild()
		if not active_mixed or view_a.stats.meshes<40 or view_a.root.find_child("HQ",true,false)==null or view_a.root.find_child("Scout",true,false)==null:
			push_error("REF-04 mixed world failed")
			get_tree().quit(1)
			return
		print("STUDIO_ENVIRONMENT_OK count=9 mixed_meshes=",view_a.stats.meshes)
	if "--studio-evolution-smoke" in OS.get_cmdline_user_args():
		if evolution_count!=4 or evolution_start<=0:
			push_error("REF05 catalog unavailable")
			get_tree().quit(1)
			return
		for i in range(evolution_count):
			source.select(evolution_start+i)
			comparison.set_pressed_no_signal(true)
			_rebuild()
			if not active_evolution or not pane_b.visible or view_a.stats.meshes<1 or view_b.stats.meshes<1:
				push_error("REF05 comparison failed "+str(i))
				get_tree().quit(1)
				return
			for player in view_a.players:
				if not player.has_animation("Idle") or not player.is_playing():
					push_error("REF05 idle unavailable")
					get_tree().quit(1)
					return
		print("STUDIO_EVOLUTION_OK count=4")
	if "--studio-civic-smoke" in OS.get_cmdline_user_args():
		if civic_count!=2 or civic_start<=0:
			push_error("Civic catalog unavailable")
			get_tree().quit(1)
			return
		for i in range(civic_count):
			source.select(civic_start+i)
			_rebuild()
			if not active_civic or view_a.stats.meshes<1 or view_a.players.is_empty():
				push_error("Civic preview missing")
				get_tree().quit(1)
				return
			for player in view_a.players:
				if not player.has_animation("Idle") or not player.is_playing():
					push_error("Civic idle unavailable")
					get_tree().quit(1)
					return
		print("STUDIO_CIVIC_OK count=2")
	if "--studio-combat-smoke" in OS.get_cmdline_user_args():
		if combat_count!=8 or combat_start<=0:
			push_error("Combat catalog unavailable")
			get_tree().quit(1)
			return
		for i in range(combat_count):
			source.select(combat_start+i)
			_rebuild()
			if not active_combat or view_a.stats.meshes<1 or view_a.players.is_empty():
				push_error("Combat preview missing")
				get_tree().quit(1)
				return
			for player in view_a.players:
				if not player.has_animation("Idle") or not player.has_animation("Attack") or not player.is_playing():
					push_error("Combat clips unavailable")
					get_tree().quit(1)
					return
		print("STUDIO_COMBAT_OK count=8")
	if "--studio-playtest-smoke" in OS.get_cmdline_user_args():
		if playtest_count!=9 or playtest_start<=0:
			push_error("Playtest catalog unavailable")
			get_tree().quit(1)
			return
		for i in range(playtest_count):
			source.select(playtest_start+i)
			_rebuild()
			if not active_playtest or view_a.stats.meshes<1 or view_a.players.is_empty():
				push_error("Playtest preview missing")
				get_tree().quit(1)
				return
			for player in view_a.players:
				if not player.has_animation("Idle") or not player.is_playing():
					push_error("Playtest idle unavailable")
					get_tree().quit(1)
					return
		print("STUDIO_PLAYTEST_OK count=9")
	if "--studio-settlement-expansion-smoke" in OS.get_cmdline_user_args():
		if settlement_expansion_count!=9 or settlement_expansion_start<=0:
			push_error("P1 settlement catalog unavailable")
			get_tree().quit(1)
			return
		for i in range(settlement_expansion_count):
			source.select(settlement_expansion_start+i)
			_rebuild()
			if not active_settlement_expansion or view_a.stats.meshes<1 or view_a.players.is_empty():
				push_error("P1 settlement preview missing")
				get_tree().quit(1)
				return
			for player in view_a.players:
				if not player.has_animation("Idle") or not player.is_playing():
					push_error("P1 idle unavailable")
					get_tree().quit(1)
					return
		print("STUDIO_SETTLEMENT_EXPANSION_OK count=9")
	if "--studio-deposit-smoke" in OS.get_cmdline_user_args():
		if deposit_count!=2 or deposit_start<=0:
			push_error("P1 deposit catalog unavailable")
			get_tree().quit(1)
			return
		for i in range(deposit_count):
			source.select(deposit_start+i)
			_rebuild()
			if not active_deposit or view_a.stats.meshes<1 or not view_a.players.is_empty():
				push_error("P1 static deposit preview missing")
				get_tree().quit(1)
				return
		print("STUDIO_DEPOSIT_OK count=2")
	if "--studio-tower-expansion-smoke" in OS.get_cmdline_user_args():
		if tower_expansion_count!=16 or tower_expansion_start<=0:
			push_error("P2 tower catalog unavailable")
			get_tree().quit(1)
			return
		for i in range(tower_expansion_count):
			source.select(tower_expansion_start+i)
			_rebuild()
			if not active_tower_expansion or view_a.stats.meshes<1 or view_a.players.is_empty():
				push_error("P2 tower preview missing")
				get_tree().quit(1)
				return
			for player in view_a.players:
				if not player.has_animation("Idle") or not player.has_animation("Attack") or not player.is_playing():
					push_error("P2 clips unavailable")
					get_tree().quit(1)
					return
		print("STUDIO_TOWER_EXPANSION_OK count=16")
	if "--studio-ground-enemy-smoke" in OS.get_cmdline_user_args():
		if ground_enemy_count!=12 or ground_enemy_start<=0:
			push_error("P3 ground enemy catalog unavailable")
			get_tree().quit(1)
			return
		for i in range(ground_enemy_count):
			source.select(ground_enemy_start+i)
			_rebuild()
			if not active_ground_enemy or view_a.stats.meshes<1 or view_a.players.is_empty():
				push_error("P3 ground enemy preview missing")
				get_tree().quit(1)
				return
			for player in view_a.players:
				if not player.has_animation("Idle") or not player.has_animation("Move") or not player.is_playing():
					push_error("P3 clips unavailable")
					get_tree().quit(1)
					return
		print("STUDIO_GROUND_ENEMY_OK count=12")
	if "--studio-air-enemy-smoke" in OS.get_cmdline_user_args():
		if air_enemy_count!=8 or air_enemy_start<=0:
			push_error("P3 air enemy catalog unavailable")
			get_tree().quit(1)
			return
		for i in range(air_enemy_count):
			source.select(air_enemy_start+i)
			_rebuild()
			if not active_air_enemy or view_a.stats.meshes<1 or view_a.players.is_empty():
				push_error("P3 air enemy preview missing")
				get_tree().quit(1)
				return
			for player in view_a.players:
				if not player.has_animation("Idle") or not player.has_animation("Move") or not player.is_playing():
					push_error("P3 air clips unavailable")
					get_tree().quit(1)
					return
		print("STUDIO_AIR_ENEMY_OK count=8")
	if "--studio-boss-smoke" in OS.get_cmdline_user_args():
		if boss_count!=8 or boss_start<=0:
			push_error("P3 boss catalog unavailable")
			get_tree().quit(1)
			return
		for i in range(boss_count):
			source.select(boss_start+i)
			_rebuild()
			if not active_boss or view_a.stats.meshes<1 or view_a.players.is_empty():
				push_error("P3 boss preview missing")
				get_tree().quit(1)
				return
			for player in view_a.players:
				if not player.has_animation("Idle") or not player.has_animation("Move") or not player.is_playing():
					push_error("P3 boss clips unavailable")
					get_tree().quit(1)
					return
		print("STUDIO_BOSS_OK count=8")
	if "--studio-civilization-smoke" in OS.get_cmdline_user_args():
		if civilization_count!=9 or civilization_start<=0:
			push_error("P4 civilization catalog unavailable")
			get_tree().quit(1)
			return
		for i in range(civilization_count):
			source.select(civilization_start+i)
			_rebuild()
			if not active_civilization or view_a.stats.meshes<1 or view_a.players.is_empty():
				push_error("P4 civilization preview missing")
				get_tree().quit(1)
				return
			for player in view_a.players:
				if not player.has_animation("Idle") or not player.is_playing():
					push_error("P4 idle unavailable")
					get_tree().quit(1)
					return
				if i>=3 and (not player.has_animation("Work") or not player.has_animation("Blocked")):
					push_error("P4 power clips unavailable")
					get_tree().quit(1)
					return
		print("STUDIO_CIVILIZATION_OK count=9")
	if "--studio-infrastructure-smoke" in OS.get_cmdline_user_args():
		if infrastructure_count!=9 or infrastructure_start<=0:
			push_error("P4 infrastructure catalog unavailable")
			get_tree().quit(1)
			return
		for i in range(infrastructure_count):
			source.select(infrastructure_start+i)
			_rebuild()
			if not active_infrastructure or view_a.stats.meshes<1 or (view_a.players.is_empty() != (i<2)):
				push_error("P4 infrastructure preview missing")
				get_tree().quit(1)
				return
			for player in view_a.players:
				if not player.has_animation("Idle") or not player.is_playing():
					push_error("P4 infrastructure idle unavailable")
					get_tree().quit(1)
					return
		print("STUDIO_INFRASTRUCTURE_OK count=9")
	if "--studio-biome-smoke" in OS.get_cmdline_user_args():
		if biome_count!=11 or biome_start<=0:
			push_error("P4 biome catalog unavailable")
			get_tree().quit(1)
			return
		for i in range(biome_count):
			source.select(biome_start+i)
			_rebuild()
			if not active_biome or view_a.stats.meshes<1 or not view_a.players.is_empty():
				push_error("P4 environment preview missing")
				get_tree().quit(1)
				return
		print("STUDIO_BIOME_OK count=11")
	if "--studio-collectible-smoke" in OS.get_cmdline_user_args():
		if collectible_count!=9 or collectible_start<=0:
			push_error("P5 collectible catalog unavailable")
			get_tree().quit(1)
			return
		for i in range(collectible_count):
			source.select(collectible_start+i)
			_rebuild()
			if not active_collectible or view_a.stats.meshes<1 or not view_a.players.is_empty():
				push_error("P5 collectible preview missing")
				get_tree().quit(1)
				return
		print("STUDIO_COLLECTIBLE_OK count=9")
	if "--studio-projectile-smoke" in OS.get_cmdline_user_args():
		if projectile_count!=14 or projectile_start<=0:
			push_error("P5 projectile catalog unavailable")
			get_tree().quit(1)
			return
		for i in range(projectile_count):
			source.select(projectile_start+i)
			_rebuild()
			if not active_projectile or view_a.stats.meshes<1 or not view_a.players.is_empty():
				push_error("P5 projectile preview missing")
				get_tree().quit(1)
				return
		print("STUDIO_PROJECTILE_OK count=14")
	if "--studio-p8-smoke" in OS.get_cmdline_user_args():
		if p8_start<=0 or p8_rows.size()!=38:
			push_error("P8 batch unavailable")
			get_tree().quit(1)
			return
		comparison.set_pressed_no_signal(false)
		for i in range(p8_rows.size()):
			source.select(p8_start+i)
			_rebuild()
			if not active_p8 or view_a.stats.meshes<1 or not error_text.is_empty():
				push_error("P8 preview failed: "+str(p8_rows[i]["id"]))
				get_tree().quit(1)
				return
			var clips: Array[String] = []
			for player in view_a.players:
				for anim in player.get_animation_list():
					if anim!="RESET" and not clips.has(anim):
						clips.append(anim)
			var expected: Array = p8_rows[i]["clips"].duplicate()
			expected.sort()
			clips.sort()
			if clips != expected:
				push_error("P8 clip roster mismatch: "+str(p8_rows[i]["id"]))
				get_tree().quit(1)
				return
		source.select(p8_start)
		comparison.set_pressed_no_signal(true)
		_rebuild()
		if not pane_b.visible or view_b.stats.meshes<1:
			push_error("P8 starter comparison failed")
			get_tree().quit(1)
			return
		_step_p8(1)
		if source.selected!=p8_start+1 or not pane_b.visible:
			push_error("P8 navigation failed")
			get_tree().quit(1)
			return
		_step_p8(1)
		if source.selected!=p8_start+2 or pane_b.visible:
			push_error("P8 non-pair navigation failed")
			get_tree().quit(1)
			return
		print("STUDIO_P8_BATCH_OK count=38 starter_compare=2")
	if "--studio-p10-smoke" in OS.get_cmdline_user_args():
		if p10_start<=0 or p10_rows.size()!=38 or p8_start<=0:
			push_error("P10/P8 batch unavailable")
			get_tree().quit(1)
			return
		for i in range(p10_rows.size()):
			comparison.set_pressed_no_signal(false)
			compare_previous.set_pressed_no_signal(false)
			source.select(p10_start+i)
			_rebuild()
			if not active_p10 or view_a.stats.meshes<1 or not error_text.is_empty():
				push_error("P10 preview failed: "+str(p10_rows[i]["id"]))
				get_tree().quit(1)
				return
			var clips: Array[String] = []
			for player in view_a.players:
				for anim in player.get_animation_list():
					if anim!="RESET" and not clips.has(anim):
						clips.append(anim)
			var expected: Array = p10_rows[i]["clips"].duplicate()
			expected.sort()
			clips.sort()
			if clips!=expected:
				push_error("P10 clip roster mismatch: "+str(p10_rows[i]["id"]))
				get_tree().quit(1)
				return
			comparison.set_pressed_no_signal(true)
			compare_previous.set_pressed_no_signal(true)
			_rebuild()
			var prior := _p10_previous_index()
			if prior<=0 or not pane_b.visible or view_b.stats.meshes<1 or not error_text.is_empty() or caption_b.text!=source.get_item_text(prior):
				push_error("P10 matched prior comparison failed")
				get_tree().quit(1)
				return
		source.select(p10_start)
		compare_previous.set_pressed_no_signal(false)
		comparison.set_pressed_no_signal(true)
		_rebuild()
		if not pane_b.visible or caption_b.text!=source.get_item_text(p10_start+1):
			push_error("P10 starter A/B comparison failed")
			get_tree().quit(1)
			return
		_step_p8(-1)
		if source.selected!=p10_start+p10_rows.size()-1:
			push_error("P10 navigation backward wrap failed")
			get_tree().quit(1)
			return
		_step_p8(1)
		if source.selected!=p10_start:
			push_error("P10 navigation forward wrap failed")
			get_tree().quit(1)
			return
		# All civic, industry and power entries must be present exactly once.
		var settlement_count := 0
		var ids := {}
		for row in p10_rows:
			if ids.has(row["id"]):
				push_error("Duplicate P10 asset id")
				get_tree().quit(1)
				return
			ids[row["id"]]=true
			if str(row["title"]).begins_with("P10 / Settlement / "):
				settlement_count += 1
		if settlement_count!=23 or ids.size()!=38 or not ids.has("hq-t4") or not ids.has("solar-panel-station"):
			push_error("P10 settlement roster mismatch")
			get_tree().quit(1)
			return
		for index in [7,30]:
			source.select(p10_start+index)
			_rebuild()
			_step_p8(1)
			if source.selected!=p10_start+index+1 or not active_p10 or view_a.stats.meshes<1:
				push_error("P10 family boundary navigation failed")
				get_tree().quit(1)
				return
			_step_p8(-1)
			if source.selected!=p10_start+index:
				push_error("P10 family boundary reverse navigation failed")
				get_tree().quit(1)
				return
		print("STUDIO_P10_SETTLEMENT_OK count=23")
		print("STUDIO_P10_BATCH_OK count=38 prior_compare=38 starter_compare=2")
	print("ASSET_STUDIO_SMOKE_OK concepts=",checks)
	get_tree().quit(0)
