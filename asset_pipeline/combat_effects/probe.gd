extends SceneTree
func _initialize() -> void:
	create_timer(80.0).timeout.connect(func(): _fail("Effect validation timeout"))
	call_deferred("_run")
func _fail(message: String) -> void:
	push_error(message)
	quit(1)
func _run() -> void:
	var directory := OS.get_environment("TOWER_EFFECT_DIR")
	var expected := int(OS.get_environment("TOWER_EFFECT_COUNT"))
	var parsed: Variant=JSON.parse_string(FileAccess.get_file_as_string(directory.path_join("manifest.json")))
	if not parsed is Dictionary or parsed.get("schema")!=1 or expected<=0 or parsed["effects"].size()!=expected:
		_fail("Invalid effect manifest")
		return
	var count := 0
	var seen: Dictionary={}
	for e: Dictionary in parsed["effects"]:
		if seen.has(e["id"]) or e["frames"].size()!=8 or e["frame_size"].size()!=2 or float(e["frame_size"][0])!=128.0 or float(e["frame_size"][1])!=128.0:
			_fail("Invalid effect identity "+str(e["id"]))
			return
		seen[e["id"]]=true
		var atlas := Image.create_empty(1024,128,false,Image.FORMAT_RGBA8)
		var hashes: Dictionary={}
		for i in range(8):
			var row: Dictionary=e["frames"][i]
			var path := directory.path_join(row["file"])
			if FileAccess.get_sha256(path)!=row["sha256"]:
				_fail("Frame hash "+path)
				return
			var image := Image.new()
			if image.load_svg_from_string(FileAccess.get_file_as_string(path))!=OK or image.get_size()!=Vector2i(128,128):
				_fail("SVG import "+path)
				return
			image.convert(Image.FORMAT_RGBA8)
			var bounds := image.get_used_rect()
			if bounds.size.x<8 or bounds.size.y<8:
				_fail("Empty effect frame "+path)
				return
			var ctx := HashingContext.new()
			ctx.start(HashingContext.HASH_SHA256)
			ctx.update(image.get_data())
			var digest := ctx.finish().hex_encode()
			hashes[digest]=true
			atlas.blit_rect(image,Rect2i(0,0,128,128),Vector2i(i*128,0))
			count+=1
		if hashes.size()<2:
			_fail("No raster motion "+str(e["id"]))
			return
		var dest := directory.path_join(e["atlas"])
		if atlas.save_png(dest)!=OK:
			_fail("Atlas export "+dest)
			return
		var reloaded := Image.load_from_file(dest)
		if reloaded==null or reloaded.get_size()!=Vector2i(1024,128):
			_fail("Atlas reload "+dest)
			return
		var texture := ImageTexture.create_from_image(reloaded)
		var frames := SpriteFrames.new()
		frames.set_animation_speed("default",float(e["fps"]))
		frames.set_animation_loop("default",bool(e["loop_suggestion"]))
		for i in range(8):
			var region := AtlasTexture.new()
			region.atlas=texture
			region.region=Rect2(i*128,0,128,128)
			frames.add_frame("default",region)
		if frames.get_frame_count("default")!=8:
			_fail("SpriteFrames "+str(e["id"]))
			return
		print("P5_EFFECT_OK ",e["id"]," raster_variants=",hashes.size())
	print("P5_EFFECT_IMPORT_OK count=",expected," frames=",count)
	quit(0)
