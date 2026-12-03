extends SceneTree
func _initialize() -> void:
	create_timer(90.0).timeout.connect(func(): _fail("Music validation timeout"))
	call_deferred("_run")
func _fail(message: String) -> void:
	push_error(message)
	quit(1)
func _run() -> void:
	var directory := OS.get_environment("TOWER_MUSIC_DIR")
	var parsed: Variant = JSON.parse_string(FileAccess.get_file_as_string(directory.path_join("manifest.json")))
	if not parsed is Dictionary or parsed.get("schema")!=1 or parsed["tracks"].size()!=7:
		_fail("Invalid music manifest")
		return
	var seen: Dictionary={}
	var loops := 0
	for e: Dictionary in parsed["tracks"]:
		var path := directory.path_join(e["file"])
		if seen.has(e["id"]) or FileAccess.get_sha256(path)!=e["sha256"]:
			_fail("Music identity "+path)
			return
		seen[e["id"]]=true
		var audio := AudioStreamWAV.load_from_file(path)
		if audio==null:
			_fail("Music load "+path)
			return
		if audio.format!=AudioStreamWAV.FORMAT_16_BITS or not audio.stereo or audio.mix_rate!=44100 or audio.loop_mode!=AudioStreamWAV.LOOP_DISABLED:
			_fail("Music format "+path)
			return
		if absf(audio.get_length()-float(e["frames"])/44100.0)>0.002:
			_fail("Music length "+path)
			return
		if bool(e["loop"]):
			if int(e["loop_begin"])!=0 or int(e["loop_end"])!=int(e["frames"]):
				_fail("Loop bounds "+path)
				return
			audio.loop_begin=int(e["loop_begin"])
			audio.loop_end=int(e["loop_end"])
			audio.loop_mode=AudioStreamWAV.LOOP_FORWARD
			if audio.loop_mode!=AudioStreamWAV.LOOP_FORWARD or audio.loop_end!=int(e["frames"]):
				_fail("Loop configuration "+path)
				return
			loops+=1
		elif int(e["loop_begin"])!=0 or int(e["loop_end"])!=0:
			_fail("Unexpected loop "+path)
			return
		print("P5_MUSIC_OK ",e["id"]," seconds=",audio.get_length())
	if loops!=5:
		_fail("Incorrect loop count")
		return
	print("P5_MUSIC_IMPORT_OK count=7 loops=5")
	quit(0)
