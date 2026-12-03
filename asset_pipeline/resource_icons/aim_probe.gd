extends SceneTree
func _initialize() -> void:
	create_timer(80.0).timeout.connect(func(): _fail("Aim hierarchy timeout"))
	call_deferred("_run")
func _fail(message: String) -> void:
	push_error(message)
	quit(1)
func _run() -> void:
	var cache := OS.get_environment("TOWER_BUILD_CACHE")
	var catalogs := {"reference-catalog":["ref01_starter_A","ref01_starter_B"],"combat-catalog":["p0_heavy-ballista","p0_slowing-tower","p0_anti-air-tower","p0_starter-commander","p0_preview-dual","p0_preview-burn","p0_preview-poison","p0_preview-slow"],"tower-expansion-catalog":["p2_cannon-tower","p2_mortar-tower","p2_battle-ship","p2_gun-tower","p2_flamethrower-tower","p2_rocket-tower","p2_machine-gun","p2_poison-tower","p2_sniper-tower","p2_laser-tower","p2_tesla-tower","p2_railgun-tower","p2_freezing-tower","p2_booster-tower","p2_road-defense-tower","p2_coin-farm"]}
	var checked := 0
	for catalog: String in catalogs:
		var folder := cache.path_join(catalog)
		var current: Variant=JSON.parse_string(FileAccess.get_file_as_string(folder.path_join("current.json")))
		if not current is Dictionary:
			_fail("Missing catalog "+catalog)
			return
		for id: String in catalogs[catalog]:
			var path := folder.path_join("generations").path_join(current["generation"]).path_join("models").path_join(id+".glb")
			var matched := false
			for entry: Dictionary in current["models"]:
				if entry["file"]==id+".glb" and FileAccess.get_sha256(path)==entry["sha256"]:
					matched=true
			if not matched:
				_fail("Model identity "+id)
				return
			var doc := GLTFDocument.new()
			var state := GLTFState.new()
			if doc.append_from_file(path,state)!=OK:
				_fail("Model import "+id)
				return
			var model := doc.generate_scene(state) as Node3D
			root.add_child(model)
			var aim := model.find_child("aim_pivot",true,false) as Node3D
			var recoil := model.find_child("recoil_slide",true,false) as Node3D
			var muzzle := model.find_child("muzzle_01",true,false) as Node3D
			var selection := model.find_child("selection_anchor",true,false) as Node3D
			if aim==null or recoil==null or muzzle==null or selection==null or aim.is_ancestor_of(selection) or not aim.is_ancestor_of(recoil) or not recoil.is_ancestor_of(muzzle):
				_fail("Hierarchy "+id)
				return
			var static_meshes: Array[Node3D]=[]
			var rest: Array[Transform3D]=[]
			var moving_meshes: Array[Node3D]=[]
			var moving_rest: Array[Transform3D]=[]
			for mesh: MeshInstance3D in model.find_children("*","MeshInstance3D",true,false):
				if aim.is_ancestor_of(mesh):
					moving_meshes.append(mesh)
					moving_rest.append(mesh.global_transform)
				else:
					static_meshes.append(mesh)
					rest.append(mesh.global_transform)
			if static_meshes.is_empty() or moving_meshes.is_empty():
				_fail("Missing fixed or rotating geometry "+id)
				return
			var initial := aim.transform
			var initial_root := model.global_transform
			var initial_selection := selection.global_transform
			for angle: float in [0.0,PI/2,PI,PI*1.5]:
				aim.transform=initial
				aim.rotate_y(angle)
				if not model.global_transform.is_equal_approx(initial_root) or not selection.global_transform.is_equal_approx(initial_selection):
					_fail("Root/selection rotated "+id)
					return
				for i in range(static_meshes.size()):
					if not static_meshes[i].global_transform.is_equal_approx(rest[i]):
						_fail("Stationary base rotated "+id)
						return
				if angle!=0.0:
					var moved := false
					for i in range(moving_meshes.size()):
						if not moving_meshes[i].global_transform.is_equal_approx(moving_rest[i]):
							moved=true
					if not moved:
						_fail("No attachment movement "+id)
						return
			checked+=1
			print("TOWER_AIM_CONTRACT_OK ",id," fixed=",static_meshes.size()," attachment=",moving_meshes.size())
			root.remove_child(model)
			model.free()
	print("TOWER_AIM_CONTRACT_READY count=",checked)
	quit(0 if checked==26 else 1)
