extends SceneTree

var failed := 0
var count := 0

func expect(ok: bool, issue: String) -> void:
	count += 1
	if not ok:
		failed += 1
		printerr("FAIL: ", issue)

func _initialize() -> void:
	var scene_path := "res://terrain_fit/river_map.tscn"
	if not ResourceLoader.exists(scene_path):
		printerr("RED: river test scene is missing")
		quit(1)
		return
	call_deferred("_run", scene_path)

func _run(scene_path: String) -> void:
	var fixture = load(scene_path).instantiate()
	root.add_child(fixture)
	var state = fixture.play
	var route: Array = state.river
	expect(route.size() == 6, "six repeatable modules")
	for i in range(1,route.size()):
		expect(state.Grid.matches(route[i-1],route[i]), "joined bank, water and flow at joint %d" % i)
	for r in range(4):
		var a: Dictionary = state.Grid.segment(false, Vector2.ZERO,r,0)
		var b: Vector2 = state.Grid.rotate_dir(Vector2(8,0),r)
		expect(state.Grid.matches(a,state.Grid.segment(true,b,(r+3)%4,8)), "rotated straight to bend join %d" % r)
		expect(not state.Grid.matches(a,state.Grid.segment(true,b,(r+3)%4,0)), "reject reset flow at rotation %d" % r)
		expect(not state.Grid.matches(a,state.Grid.segment(true,b,(r+3)%4,8,1.5)), "reject wrong wet width at rotation %d" % r)
	for x in [-1,0,15,16]:
		for z in range(2,6):
			expect(state.is_wet(Vector2i(x,z)), "river uninterrupted at plot edge %s" % Vector2i(x,z))
		expect(not state.is_wet(Vector2i(x,1)), "dry bank near plot edge")
	expect(fixture.water_segments == route.size(), "every joined segment has its own water mesh")
	expect(fixture.bank_segments == route.size()*2, "both banks are distinct from water")
	expect(fixture.bank_floor_contact(0) and fixture.bank_floor_contact(16), "banks meet shared terrain elevations at plot edges")
	expect(fixture.actual_water_seam(0) and fixture.actual_water_seam(16), "actual mesh vertices and UV phase match at both plot seams")
	expect(fixture.route_shader_uses_phase(), "water animation runs along shared flow coordinates")
	expect(state.route().is_empty(), "cart cannot cross unbridged water")
	expect(not fixture.build_hydro(Vector2i(10,1)), "hydro touching a dry bank rejected")
	expect(fixture.build_hydro(Vector2i(10,3)), "hydro placed wholly in water with bypass clear")
	expect(fixture.hydro_models.size() == 1, "visible hydro model follows state")
	expect(state.is_wet(Vector2i(10,3)) and not state.is_walkable(Vector2i(10,3)), "hydro does not dry the river")
	expect(state.hydro_output() > 0, "test generator produces power")
	expect(not fixture.build_hydro(Vector2i(10,3)), "duplicate hydro rejected")
	expect(not fixture.build_bridge(Vector2i(10,3)), "bridge cannot overlap hydro")
	expect(not fixture.build_bridge(Vector2i(13,4)), "bridge must start at proper crossing anchor")
	expect(fixture.build_bridge(Vector2i(13,3)), "bridge spans to two dry approaches")
	expect(fixture.bridge_models.size() == 1, "visible deck is present")
	var crossing: Array = state.route()
	expect(crossing.size() > 2 and crossing.front()==state.START and crossing.back()==state.GOAL, "cart route travels across river")
	for pos in crossing:
		expect(state.is_walkable(pos), "cart path does not enter unbridged water")
	expect(state.is_wet(Vector2i(13,3)) and not state.can_build_land(Vector2i(13,3)), "bridge adds traversal, not dry buildable land")
	expect(not fixture.build_hydro(Vector2i(13,3)), "hydro cannot overlap bridge")
	expect(not fixture.build_bridge(Vector2i(13,3)), "duplicate bridge rejected")
	expect(fixture.build_hydro(Vector2i(4,2)), "first bank-side turbine fits")
	expect(not fixture.build_hydro(Vector2i(4,4)), "second turbine cannot block remaining water bypass")
	expect(not fixture.build_bridge(Vector2i(-9,3)), "off-map plan rejected")
	expect(fixture.start_cart_crossing(), "cart can start from the actual scene handler")
	fixture._process(20.0)
	expect(fixture.cart_arrived(), "cart arrives at opposite bank")
	fixture.reset_test_map()
	expect(state.hydro_output() == 0 and state.route().is_empty() and fixture.bridge_models.is_empty(), "reset clears only fixture state")
	fixture.queue_free()
	print("TOWER_RIVER_MAP: %d checks, %d failures" % [count,failed])
	quit(0 if failed == 0 else 1)
