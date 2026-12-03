extends SceneTree
func _initialize() -> void:
	create_timer(70.0).timeout.connect(func(): _fail("Audio validation timeout"))
	call_deferred("_run")
func _fail(message: String) -> void:
	push_error(message)
	quit(1)
func _run() -> void:
	var directory := OS.get_environment("TOWER_AUDIO_DIR")
	var parsed: Variant = JSON.parse_string(FileAccess.get_file_as_string(directory.path_join("manifest.json")))
	if not parsed is Dictionary or parsed.get("schema")!=1 or parsed["sounds"].size()!=20:
		_fail("Invalid audio manifest")
		return
	var seen: Dictionary={}
	for e: Dictionary in parsed["sounds"]:
		var path := directory.path_join(e["file"])
		if seen.has(e["id"]) or FileAccess.get_sha256(path)!=e["sha256"]:
			_fail("Audio identity "+path)
			return
		seen[e["id"]]=true
		var audio := AudioStreamWAV.load_from_file(path)
		if audio==null:
			_fail("WAV load "+path)
			return
		if audio.format!=AudioStreamWAV.FORMAT_16_BITS or audio.stereo or audio.mix_rate!=44100 or audio.loop_mode!=AudioStreamWAV.LOOP_DISABLED:
			_fail("Audio format "+path)
			return
		if absf(audio.get_length()-float(e["frames"])/44100.0)>0.002:
			_fail("Audio length "+path)
			return
		print("P5_AUDIO_OK ",e["id"]," seconds=",audio.get_length())
	print("P5_AUDIO_IMPORT_OK count=20")
	quit(0)
