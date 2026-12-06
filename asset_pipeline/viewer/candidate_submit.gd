extends AcceptDialog
# The worker only runs the fixed local Python bridge; it never touches the scene tree.
signal submitted
const FAMILIES := ["quadruped","biped","multiped","wheels","tracked","flying","turret","industrial","rotary","piston"]
var model_label: Label
var original_label: Label
var family: OptionButton
var fps: OptionButton
var model_picker: FileDialog
var original_picker: FileDialog
var message_label: Label
var choose_model: Button
var choose_original: Button
var clear_original: Button
var model_path := ""
var original_path := ""
var worker: Thread

func _ready() -> void:
	title = "Submit candidate for review"
	ok_button_text = "Validate and add"
	dialog_hide_on_ok = false
	var stack := VBoxContainer.new()
	stack.custom_minimum_size = Vector2(520,0)
	add_child(stack)
	var intro := Label.new()
	intro.text = "Select an exported GLB. For a correction, also choose the original GLB. Nothing is installed in the game."
	intro.autowrap_mode = TextServer.AUTOWRAP_WORD_SMART
	stack.add_child(intro)
	choose_model = Button.new()
	choose_model.text = "Choose candidate GLB"
	stack.add_child(choose_model)
	model_label = Label.new()
	model_label.text = "No candidate selected"
	model_label.text_overrun_behavior = TextServer.OVERRUN_TRIM_ELLIPSIS
	stack.add_child(model_label)
	choose_original = Button.new()
	choose_original.text = "Choose original GLB (correction only)"
	stack.add_child(choose_original)
	original_label = Label.new()
	original_label.text = "New Codex model (no original)"
	original_label.text_overrun_behavior = TextServer.OVERRUN_TRIM_ELLIPSIS
	stack.add_child(original_label)
	clear_original = Button.new()
	clear_original.text = "Clear original"
	stack.add_child(clear_original)
	clear_original.pressed.connect(func(): original_path=""; original_label.text="New Codex model (no original)")
	var family_label := Label.new()
	family_label.text = "Rig family"
	stack.add_child(family_label)
	family = OptionButton.new()
	family.add_item("Choose rig family")
	for id in FAMILIES:
		family.add_item(id.capitalize())
	stack.add_child(family)
	var fps_label := Label.new()
	fps_label.text = "Animation import baking rate (use 60 for tested 2× Scout timing)"
	fps_label.autowrap_mode = TextServer.AUTOWRAP_WORD_SMART
	stack.add_child(fps_label)
	fps = OptionButton.new()
	for rate in [30,60,120]:
		fps.add_item(str(rate)+" FPS",rate)
	stack.add_child(fps)
	message_label = Label.new()
	message_label.autowrap_mode = TextServer.AUTOWRAP_WORD_SMART
	stack.add_child(message_label)
	model_picker = make_picker()
	original_picker = make_picker()
	choose_model.pressed.connect(func(): model_picker.popup_centered_ratio(0.8))
	choose_original.pressed.connect(func(): original_picker.popup_centered_ratio(0.8))
	model_picker.file_selected.connect(func(path): model_path=path;model_label.text=path.get_file())
	original_picker.file_selected.connect(func(path): original_path=path;original_label.text=path.get_file())
	confirmed.connect(_submit)
	close_requested.connect(func(): if worker==null: hide())
	set_process(false)

func make_picker() -> FileDialog:
	var picker := FileDialog.new()
	picker.access = FileDialog.ACCESS_FILESYSTEM
	picker.file_mode = FileDialog.FILE_MODE_OPEN_FILE
	picker.filters = PackedStringArray(["*.glb,*.GLB ; GLB model"])
	add_child(picker)
	return picker

func busy_state(on: bool) -> void:
	for control in [choose_model,choose_original,clear_original,family,fps,get_ok_button()]:
		control.disabled=on
	set_process(on)

func _submit() -> void:
	if worker!=null:
		return
	if model_path.is_empty() or family.selected<1:
		message_label.text="Choose a model and its rig family."
		return
	var cache := OS.get_environment("TOWER_BUILD_CACHE")
	if cache.is_empty():
		cache=OS.get_environment("HOME").path_join("tower-build-cache")
	var godot := OS.get_environment("GODOT_STUDIO_BIN")
	if godot.is_empty():
		godot=OS.get_executable_path()
	var script := ProjectSettings.globalize_path("res://../rig_studio/candidate_submit.py").simplify_path()
	var args := PackedStringArray([script,"--cache",cache,"--godot",godot,"--model",model_path,"--family",FAMILIES[family.selected-1],"--bake-fps",str(fps.get_selected_id())])
	if not original_path.is_empty():
		args.append_array(PackedStringArray(["--original",original_path]))
	message_label.text="Validating local candidate…"
	worker=Thread.new()
	if worker.start(_execute.bind(args))!=OK:
		worker=null
		message_label.text="Could not start validation."
		return
	busy_state(true)

static func _execute(args: PackedStringArray) -> Dictionary:
	var output: Array = []
	var code := OS.execute("/usr/bin/python3",args,output,true)
	return {"code":code,"output":str(output[0]) if not output.is_empty() else ""}

func _process(_delta: float) -> void:
	if worker==null or worker.is_alive():
		return
	var result: Dictionary = worker.wait_to_finish()
	worker=null
	busy_state(false)
	if result["code"]==0 and String(result["output"]).contains("RS_CANDIDATE_INTAKE_OK "):
		message_label.text="Validated and added to Candidate inbox. Preview only."
		submitted.emit()
	else:
		message_label.text=String(result["output"]).right(1200) if not String(result["output"]).is_empty() else "Validation failed."

func _exit_tree() -> void:
	if worker!=null:
		worker.wait_to_finish()
		worker=null
