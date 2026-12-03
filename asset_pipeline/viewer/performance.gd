extends Node3D
# Standalone reference rendering benchmark. Never drives gameplay simulation.
const SPECS = [
	["reference-catalog","ref01_starter_A"],
	["extraction-catalog","ref02_lumber"],
	["landmark-catalog","ref03_raw-warehouse"],
	["environment-catalog","ref04_scout"],
	["environment-catalog","ref04_vegetation"],
	["evolution-catalog","ref05_tower-industrial"]
]
const COUNTS = [100,300,1000]
var templates: Array[Node3D] = []
var identities: Array[Dictionary] = []
var population: Node3D
var camera: Camera3D
var status: Label
var start_button: Button
var back_button: Button
var running := false
var smoke := false
var headless := false
var output := ""
var cache_root := ""
var prior_fps := 60
var prior_vsync := DisplayServer.VSYNC_ENABLED
var old_size := Vector2i.ZERO
var old_mode := DisplayServer.WINDOW_MODE_WINDOWED
var failure := ""
var shadow_light: DirectionalLight3D
var shadow_toggle: CheckButton
var animation_toggle: CheckButton
var resolution: OptionButton

func _ready() -> void:
	headless = DisplayServer.get_name()=="headless"
	smoke = OS.get_cmdline_user_args().has("--lab-smoke")
	cache_root=OS.get_environment("TOWER_BUILD_CACHE")
	if cache_root.is_empty(): cache_root=OS.get_environment("HOME").path_join("tower-build-cache")
	for arg in OS.get_cmdline_user_args():
		if arg.begins_with("--lab-output="): output=arg.trim_prefix("--lab-output=")
	if output.is_empty(): output=ProjectSettings.globalize_path("user://reports").path_join("performance-"+Time.get_datetime_string_from_system(true).replace(":","-")+".json")
	var world := WorldEnvironment.new()
	var env := Environment.new()
	env.background_mode=Environment.BG_COLOR
	env.background_color=Color("53595e")
	env.ambient_light_source=Environment.AMBIENT_SOURCE_COLOR
	env.ambient_light_color=Color("e9e9e5")
	env.ambient_light_energy=.65
	world.environment=env
	add_child(world)
	shadow_light=DirectionalLight3D.new()
	shadow_light.rotation_degrees=Vector3(-55,-25,0)
	shadow_light.light_energy=.95
	shadow_light.shadow_enabled=true
	add_child(shadow_light)
	camera=Camera3D.new()
	camera.projection=Camera3D.PROJECTION_ORTHOGONAL
	camera.current=true
	add_child(camera)
	var layer := CanvasLayer.new()
	add_child(layer)
	var panel := PanelContainer.new()
	panel.set_anchors_and_offsets_preset(Control.PRESET_TOP_WIDE)
	layer.add_child(panel)
	var v := VBoxContainer.new()
	panel.add_child(v)
	var bar := HBoxContainer.new()
	v.add_child(bar)
	var title := Label.new()
	title.text="REFERENCE PERFORMANCE LAB"
	bar.add_child(title)
	resolution=OptionButton.new()
	resolution.add_item("1280 × 800")
	resolution.add_item("1920 × 1080")
	bar.add_child(resolution)
	shadow_toggle=CheckButton.new()
	shadow_toggle.text="Shadows"
	shadow_toggle.button_pressed=true
	bar.add_child(shadow_toggle)
	animation_toggle=CheckButton.new()
	animation_toggle.text="Animations"
	animation_toggle.button_pressed=true
	bar.add_child(animation_toggle)
	start_button=Button.new()
	start_button.text="Run 100 / 300 / 1000"
	start_button.pressed.connect(_run)
	bar.add_child(start_button)
	back_button=Button.new()
	back_button.text="Back to Studio"
	back_button.pressed.connect(func(): get_tree().change_scene_to_file("res://Studio.tscn"))
	bar.add_child(back_button)
	status=Label.new()
	status.text="Mixed references; full detail. Runs without frame cap or VSync. Results are local."
	status.autowrap_mode=TextServer.AUTOWRAP_WORD_SMART
	v.add_child(status)
	if smoke: call_deferred("_run")

func _load_template(spec: Array) -> bool:
	var catalog: String = spec[0]
	var id: String = spec[1]
	var folder := cache_root.path_join(catalog)
	var pointer: Variant=JSON.parse_string(FileAccess.get_file_as_string(folder.path_join("current.json")))
	if not pointer is Dictionary or pointer.get("schema")!=1:
		failure="Missing catalog: "+catalog
		return false
	var key: String=str(pointer.get("generation",""))
	var regex := RegEx.new()
	regex.compile("^[0-9a-f]{64}$")
	if regex.search(key)==null:
		failure="Invalid generation: "+catalog
		return false
	var filename := id+".glb"
	var entry: Dictionary={}
	for item in pointer.get("models",[]):
		if item is Dictionary and item.get("file")==filename: entry=item;break
	if entry.is_empty():
		failure="Missing asset: "+id
		return false
	var path := folder.path_join("generations").path_join(key).path_join("models").path_join(filename)
	var file := FileAccess.open(path,FileAccess.READ)
	if file==null or file.get_length()<20 or file.get_length()!=int(entry.get("bytes",0)) or file.get_length()>32*1024*1024:
		failure="Invalid file size: "+id
		return false
	file.close()
	if FileAccess.get_sha256(path)!=entry.get("sha256",""):
		failure="Hash mismatch: "+id
		return false
	var doc := GLTFDocument.new()
	var state := GLTFState.new()
	if doc.append_from_file(path,state)!=OK:
		failure="Import failed: "+id
		return false
	var model := doc.generate_scene(state) as Node3D
	if model==null:
		failure="Missing model root: "+id
		return false
	templates.append(model)
	identities.append({"asset":id,"generation":key,"sha256":entry["sha256"]})
	return true

func _make_population(count: int,animate: bool) -> Dictionary:
	if population!=null:
		remove_child(population)
		population.free()
	population=Node3D.new()
	add_child(population)
	var side := ceili(sqrt(float(count)))
	var meshes := 0
	var surfaces := 0
	var triangles := 0
	var players := 0
	var spacing := 1.5
	for i in range(count):
		var model := templates[i%templates.size()].duplicate() as Node3D
		population.add_child(model)
		model.position=Vector3((i%side-(side-1)*.5)*spacing,0,(floori(float(i)/side)-(side-1)*.5)*spacing)
		for mesh: MeshInstance3D in model.find_children("*","MeshInstance3D",true,false):
			meshes+=1
			if mesh.mesh!=null:
				surfaces+=mesh.mesh.get_surface_count()
				for s in range(mesh.mesh.get_surface_count()):
					var arrays := mesh.mesh.surface_get_arrays(s)
					if arrays[Mesh.ARRAY_INDEX]!=null and arrays[Mesh.ARRAY_INDEX].size()>0:
						triangles+=int(arrays[Mesh.ARRAY_INDEX].size()/3)
					elif arrays[Mesh.ARRAY_VERTEX]!=null:
						triangles+=int(arrays[Mesh.ARRAY_VERTEX].size()/3)
		for player: AnimationPlayer in model.find_children("*","AnimationPlayer",true,false):
			if not animate: continue
			var clip_name := ""
			for candidate in ["Move","Work","Attack","Idle"]:
				if player.has_animation(candidate):
					clip_name=candidate;break
			if not clip_name.is_empty():
				var anim := player.get_animation(clip_name)
				anim.loop_mode=Animation.LOOP_LINEAR
				player.play(clip_name)
				player.seek(anim.length*float(i%13)/13.0,true)
				players+=1
	var focus := Vector3(0,.3,0)
	camera.position=focus+Vector3(.13,.866,.483)*float(side)*spacing*2.5
	camera.look_at(focus)
	camera.size=float(side)*spacing*1.65
	return {"instances":count,"mesh_instances":meshes,"material_surfaces":surfaces,"source_triangles":triangles,"animation_players":players}

func _percentile(sorted_values: Array[float],q: float) -> float:
	return sorted_values[clampi(ceili(q*sorted_values.size())-1,0,sorted_values.size()-1)]

func _run() -> void:
	if running:return
	running=true
	start_button.disabled=true
	back_button.disabled=true
	shadow_toggle.disabled=true
	animation_toggle.disabled=true
	resolution.disabled=true
	for template in templates:template.free()
	templates.clear()
	identities.clear()
	prior_fps=Engine.max_fps
	prior_vsync=DisplayServer.window_get_vsync_mode()
	old_size=DisplayServer.window_get_size()
	old_mode=DisplayServer.window_get_mode()
	Engine.max_fps=0
	if not headless:
		DisplayServer.window_set_mode(DisplayServer.WINDOW_MODE_WINDOWED)
		DisplayServer.window_set_size(Vector2i(1280,800) if resolution.selected==0 else Vector2i(1920,1080))
		DisplayServer.window_set_vsync_mode(DisplayServer.VSYNC_DISABLED)
	shadow_light.shadow_enabled=shadow_toggle.button_pressed
	for spec in SPECS:
		if not _load_template(spec):
			_finish(false)
			return
	var rows: Array[Dictionary]=[]
	var warmup := 5 if smoke else 120
	var samples := 8 if smoke else 300
	for count: int in COUNTS:
		status.text="Preparing "+str(count)+" instances…"
		await get_tree().process_frame
		var start := Time.get_ticks_usec()
		var row := _make_population(count,animation_toggle.button_pressed)
		row["population_build_ms"]=(Time.get_ticks_usec()-start)/1000.0
		if row["mesh_instances"]<count or population.get_child_count()!=count:
			failure="Population mismatch"
			_finish(false)
			return
		status.text="Measuring "+str(count)+" instances…"
		for i in range(warmup):await get_tree().process_frame
		var times: Array[float]=[]
		var draws: Array[float]=[]
		var rendered: Array[float]=[]
		var primitives: Array[float]=[]
		var last := Time.get_ticks_usec()
		for i in range(samples):
			await get_tree().process_frame
			var now := Time.get_ticks_usec()
			times.append((now-last)/1000.0);last=now
			draws.append(Performance.get_monitor(Performance.RENDER_TOTAL_DRAW_CALLS_IN_FRAME))
			rendered.append(Performance.get_monitor(Performance.RENDER_TOTAL_OBJECTS_IN_FRAME))
			primitives.append(Performance.get_monitor(Performance.RENDER_TOTAL_PRIMITIVES_IN_FRAME))
		times.sort();draws.sort();rendered.sort();primitives.sort()
		row["sample_frames"]=samples
		row["frame_ms_p50"]=_percentile(times,.50) if not headless and not smoke else null
		row["frame_ms_p95"]=_percentile(times,.95) if not headless and not smoke else null
		row["frame_ms_p99"]=_percentile(times,.99) if not headless and not smoke else null
		row["draw_calls_p50"]=_percentile(draws,.5) if not headless and not smoke else null
		row["rendered_objects_p50"]=_percentile(rendered,.5) if not headless and not smoke else null
		row["rendered_primitives_p50"]=_percentile(primitives,.5) if not headless and not smoke else null
		row["static_memory_bytes"]=Performance.get_monitor(Performance.MEMORY_STATIC)
		row["video_memory_bytes"]=Performance.get_monitor(Performance.RENDER_VIDEO_MEM_USED) if not headless and not smoke else null
		rows.append(row)
		print("LAB_POPULATION_OK ",JSON.stringify(row))
	var report := {"schema":1,"kind":"reference-render-benchmark","headless":headless,"smoke":smoke,
		"graphics_measurement":not headless and not smoke,"release_certification":false,
		"engine":Engine.get_version_info(),"os":OS.get_name(),"display":DisplayServer.get_name(),
		"renderer":RenderingServer.get_current_rendering_method(),"adapter":RenderingServer.get_video_adapter_name(),
		"viewport":str(get_viewport().get_visible_rect().size),"window_size":str(DisplayServer.window_get_size()),
		"requested_window_size":"1280x800" if resolution.selected==0 else "1920x1080",
		"vsync":str(DisplayServer.window_get_vsync_mode()),"frame_cap":Engine.max_fps,
		"cpu":OS.get_processor_name(),"logical_processors":OS.get_processor_count(),
		"shadows":shadow_toggle.button_pressed,"animations":animation_toggle.button_pressed,
		"assets":identities,"rows":rows,"notes":"Wall-clock process-frame intervals, not GPU-only timing; no game simulation. Hardware conditions not controlled."}
	DirAccess.make_dir_recursive_absolute(output.get_base_dir())
	var file := FileAccess.open(output+".tmp",FileAccess.WRITE)
	if file==null:
		failure="Cannot save report"
		_finish(false)
		return
	file.store_string(JSON.stringify(report,"  "));file.close()
	if DirAccess.rename_absolute(output+".tmp",output)!=OK:
		failure="Cannot publish report"
		_finish(false)
		return
	print("PERFORMANCE_LAB_OK count=3 headless=",headless," report=",output)
	status.text="Completed. Report: "+output
	_finish(true)

func _finish(ok: bool) -> void:
	if not ok:
		status.text=failure
		push_error(failure)
	if population!=null:
		remove_child(population);population.free();population=null
	Engine.max_fps=prior_fps
	if not headless:
		DisplayServer.window_set_vsync_mode(prior_vsync)
		DisplayServer.window_set_size(old_size)
		DisplayServer.window_set_mode(old_mode)
	running=false
	start_button.disabled=false
	back_button.disabled=false
	resolution.disabled=false
	shadow_toggle.disabled=false
	animation_toggle.disabled=false
	if smoke:get_tree().quit(0 if ok else 1)

func _exit_tree() -> void:
	for template in templates:template.free()
