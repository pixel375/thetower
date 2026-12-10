extends Node3D

const Play = preload("res://terrain_fit/play_state.gd")
const WATER_SHADER = preload("res://terrain_fit/water.gdshader")
const WATER_Y := -0.18
const DECK_Y := 0.12
var play = Play.new()
var water_segments := 0
var bank_segments := 0
var bridge_models: Dictionary = {}
var hydro_models: Dictionary = {}
var bank_contacts: Dictionary = {}
var live_turbines: Array[Node3D] = []
var water_meshes: Array[MeshInstance3D] = []
var water_material: ShaderMaterial
var camera: Camera3D
var cart: MeshInstance3D
var notice: Label
var hover: MeshInstance3D
var hover_cell := Vector2i(13,3)
var mode := "bridge"
var cart_route: Array[Vector2i] = []
var cart_distance := 0.0
var arrived := false

func _ready() -> void:
	var ambient := WorldEnvironment.new()
	ambient.environment = Environment.new()
	ambient.environment.background_mode = Environment.BG_COLOR
	ambient.environment.background_color = Color("#253039")
	ambient.environment.ambient_light_source = Environment.AMBIENT_SOURCE_COLOR
	ambient.environment.ambient_light_color = Color("#ced9d7")
	ambient.environment.ambient_light_energy = 0.72
	add_child(ambient)
	var sun := DirectionalLight3D.new()
	sun.rotation_degrees = Vector3(-62,-35,0)
	sun.light_energy = 1.15
	add_child(sun)
	camera = Camera3D.new()
	camera.projection = Camera3D.PROJECTION_ORTHOGONAL
	camera.size = 28
	add_child(camera)
	camera.position = Vector3(24,34,29)
	camera.look_at(Vector3(12,0,0))
	camera.current = true
	water_material = ShaderMaterial.new()
	water_material.shader = WATER_SHADER
	build_terrain()
	make_ui()
	hover = block(self,Vector3.ZERO,Vector3(0.94,0.035,0.94),Color("#daca78"))
	cart = block(self,cell_position(play.START,0.39),Vector3(0.52,0.57,0.62),Color("#e6b260"))
	select_mode("bridge")

func mat(color: Color) -> StandardMaterial3D:
	var material := StandardMaterial3D.new()
	material.albedo_color = color
	material.cull_mode = BaseMaterial3D.CULL_DISABLED
	return material

func block(parent: Node3D, pos: Vector3, size: Vector3, color: Color) -> MeshInstance3D:
	var node := MeshInstance3D.new()
	var mesh := BoxMesh.new()
	mesh.size = size
	node.mesh = mesh
	node.material_override = mat(color)
	parent.add_child(node)
	node.position = pos
	return node

func cell_position(cell: Vector2i, height: float) -> Vector3:
	return Vector3(cell.x + 0.5,height,cell.y + 0.5)

func make_surface() -> SurfaceTool:
	var tool := SurfaceTool.new()
	tool.begin(Mesh.PRIMITIVE_TRIANGLES)
	return tool

func face(tool: SurfaceTool, points: Array[Vector2], heights: Array[float], uv: Array[Vector2]) -> void:
	for i in range(3):
		tool.set_uv(uv[i])
		tool.add_vertex(Vector3(points[i].x,heights[i],points[i].y))

func bolt(tool: SurfaceTool, material: Material, title: String) -> void:
	tool.generate_normals()
	var node := MeshInstance3D.new()
	node.name = title
	node.mesh = tool.commit()
	node.material_override = material
	add_child(node)
	if material == water_material:
		water_meshes.append(node)

func strip(piece: Dictionary, a: int, b: int, h1: float, h2: float, material: Material, title: String) -> void:
	var tool := make_surface()
	for i in range(piece.frames.size()-1):
		var row: Dictionary = piece.frames[i]
		var next: Dictionary = piece.frames[i+1]
		var first := Vector2(0,row.phase)
		var second := Vector2(1,row.phase)
		var third := Vector2(0,next.phase)
		var fourth := Vector2(1,next.phase)
		face(tool,[row.points[a],next.points[a],row.points[b]],[h1,h1,h2],[first,third,second])
		face(tool,[next.points[a],next.points[b],row.points[b]],[h1,h2,h2],[third,fourth,second])
	bolt(tool,material,title)

func outer(piece: Dictionary) -> PackedVector2Array:
	var area := PackedVector2Array()
	for row in piece.frames:
		area.append(row.points[0])
	for i in range(piece.frames.size()-1,-1,-1):
		area.append(piece.frames[i].points[3])
	return area

func build_terrain() -> void:
	var shoulders: Array[PackedVector2Array] = []
	var bounds: Array[Rect2] = []
	for p in play.river:
		shoulders.append(outer(p))
		bounds.append(Rect2(p.origin,Vector2(8,8)))
		strip(p,0,1,0,WATER_Y,mat(Color("#806b51")),"Bank")
		strip(p,2,3,WATER_Y,0,mat(Color("#806b51")),"Bank")
		strip(p,1,2,WATER_Y,WATER_Y,water_material,"Water")
		water_segments += 1
		bank_segments += 2
		for edge in [p.frames.front(),p.frames.back()]:
			for j in [0,3]:
				var pt: Vector2 = edge.points[j]
				if is_equal_approx(pt.x,float(roundi(pt.x))) and roundi(pt.x) % 16 == 0:
					var set_at: Dictionary = bank_contacts.get(int(pt.x),{})
					set_at[pt] = 1+int(set_at.get(pt,0))
					bank_contacts[int(pt.x)] = set_at
	var grass := make_surface()
	for x in range(play.BOUNDS.position.x,play.BOUNDS.end.x):
		for z in range(play.BOUNDS.position.y,play.BOUNDS.end.y):
			var origin := Vector2(x,z)
			var cell := PackedVector2Array([origin,origin+Vector2.RIGHT,origin+Vector2.ONE,origin+Vector2.DOWN])
			var fragments: Array[PackedVector2Array] = [cell]
			for j in range(shoulders.size()):
				if not Rect2(origin,Vector2.ONE).intersects(bounds[j]):
					continue
				var next: Array[PackedVector2Array] = []
				for part in fragments:
					next.append_array(Geometry2D.clip_polygons(part,shoulders[j]))
				fragments = next
			for part in fragments:
				var triangles := Geometry2D.triangulate_polygon(part)
				for j in range(0,triangles.size(),3):
					var f: Array[Vector2] = [part[triangles[j]],part[triangles[j+1]],part[triangles[j+2]]]
					face(grass,f,[0.0,0.0,0.0],f)
	bolt(grass,mat(Color("#6a8756")),"Grid ground")
	for x in [0,16]:
		# Plot boundary markers stop before the bank and do not obstruct anything.
		for z in [-3,7]:
			block(self,Vector3(x,0.013,z),Vector3(0.075,0.022,1.25),Color("#d7c698"))
	for cell in [play.START,play.GOAL]:
		block(self,cell_position(cell,0.02),Vector3(0.84,0.031,0.84),Color("#e5bf79"))

func bank_floor_contact(plot_edge: int) -> bool:
	var hits: Dictionary = bank_contacts.get(plot_edge,{})
	return hits.size() == 2 and hits.values().all(func(n): return n == 2)

func actual_water_seam(x: int) -> bool:
	var pairs: Dictionary = {}
	for water in water_meshes:
		var arrays := water.mesh.surface_get_arrays(0)
		var vertices: PackedVector3Array = arrays[Mesh.ARRAY_VERTEX]
		var uv: PackedVector2Array = arrays[Mesh.ARRAY_TEX_UV]
		var seen: Dictionary = {}
		for i in range(vertices.size()):
			var v := vertices[i]
			if v.x != x or not is_equal_approx(v.y,WATER_Y):
				continue
			var key := Vector2(v.z,uv[i].x)
			seen[key] = uv[i].y
		for key in seen:
			if not pairs.has(key): pairs[key] = []
			pairs[key].append(seen[key])
	return pairs.size() == 2 and pairs.values().all(func(p): return p.size()==2 and is_equal_approx(p[0],p[1]))

func route_shader_uses_phase() -> bool:
	return water_material.shader == WATER_SHADER and WATER_SHADER.code.contains("UV.y") and WATER_SHADER.code.contains("TIME")

func build_bridge(at: Vector2i) -> bool:
	if not play.add_bridge(at):
		return false
	var mesh := Node3D.new()
	add_child(mesh)
	bridge_models[at] = mesh
	var x := at.x + 0.5
	block(mesh,Vector3(x,DECK_Y-0.06,4),Vector3(0.90,0.12,4.85),Color("#8c6748"))
	for end in [1.29,6.71]:
		var incline := block(mesh,Vector3(x,0.037,end),Vector3(0.9,0.06,0.62),Color("#8c6748"))
		incline.rotation.x = -0.195 if end < 4 else 0.195
	for z in range(2,6):
		block(mesh,Vector3(x,DECK_Y+0.006,z+0.5),Vector3(0.93,0.018,0.1),Color("#bb946a"))
	for side in [-0.42,0.42]:
		block(mesh,Vector3(x+side,0.35,4),Vector3(0.07,0.12,4.8),Color("#b28e68"))
	return true

func build_hydro(at: Vector2i) -> bool:
	if not play.add_hydro(at):
		return false
	var mesh := Node3D.new()
	add_child(mesh)
	hydro_models[at] = mesh
	var center := Vector3(at.x+1.0,0.15,at.y+1.0)
	block(mesh,center,Vector3(1.78,0.56,1.8),Color("#746f63"))
	var wheel := Node3D.new()
	mesh.add_child(wheel)
	wheel.position = center + Vector3(0,0.31,0)
	for i in range(6):
		var spoke := Node3D.new()
		wheel.add_child(spoke)
		spoke.rotation.z = i*TAU/6
		block(spoke,Vector3(0,0.42,0),Vector3(0.13,0.29,0.75),Color("#b59d78"))
	live_turbines.append(wheel)
	return true

func make_ui() -> void:
	var layer := CanvasLayer.new()
	add_child(layer)
	var ui := VBoxContainer.new()
	layer.add_child(ui)
	ui.position = Vector2(22,18)
	var title := Label.new()
	title.text = "THE TOWER    /    SETTLEMENT RIVER TEST"
	title.add_theme_font_size_override("font_size",24)
	ui.add_child(title)
	var controls := HBoxContainer.new()
	ui.add_child(controls)
	for entry in [["Bridge (B)",select_mode.bind("bridge")],["Hydro (H)",select_mode.bind("hydro")],["Send cart (C)",cart_requested],["Reset (R)",reset_test_map]]:
		var button := Button.new()
		button.text = entry[0]
		button.pressed.connect(entry[1])
		controls.add_child(button)
	notice = Label.new()
	ui.add_child(notice)

func select_mode(new_mode: String) -> void:
	mode = new_mode
	report("Start at the gold cursor. Arrows move it; Enter places. %s mode." % mode.capitalize())

func report(message: String) -> void:
	notice.text = "%s   •   Fixture hydro: %d" % [message,play.hydro_output()]

func place_selected() -> void:
	var ok := build_bridge(hover_cell) if mode == "bridge" else build_hydro(hover_cell)
	report(("%s placed" % mode.capitalize() if ok else "This footprint does not fit") + " at " + str(hover_cell))

func _unhandled_input(event: InputEvent) -> void:
	if event is InputEventKey and event.pressed and not event.echo:
		match event.keycode:
			KEY_B: select_mode("bridge")
			KEY_H: select_mode("hydro")
			KEY_C: cart_requested()
			KEY_R: reset_test_map()
			KEY_LEFT: hover_cell += Vector2i.LEFT
			KEY_RIGHT: hover_cell += Vector2i.RIGHT
			KEY_UP: hover_cell += Vector2i.UP
			KEY_DOWN: hover_cell += Vector2i.DOWN
			KEY_ENTER: place_selected()
			_: return
		hover_cell = hover_cell.clamp(play.BOUNDS.position,play.BOUNDS.end - Vector2i.ONE)
	if event is InputEventMouseMotion or (event is InputEventMouseButton and event.pressed and event.button_index == MOUSE_BUTTON_LEFT):
		var hit = Plane(Vector3.UP,WATER_Y).intersects_ray(camera.project_ray_origin(event.position),camera.project_ray_normal(event.position))
		if hit != null:
			var cursor := Vector2i(floori(hit.x),floori(hit.z))
			if play.BOUNDS.has_point(cursor):
				hover_cell = cursor
				if event is InputEventMouseButton:
					place_selected()

func start_cart_crossing() -> bool:
	cart_route = play.route()
	cart_distance = 0
	arrived = false
	cart.position = cell_position(play.START,0.39)
	return not cart_route.is_empty()

func cart_requested() -> void:
	report("Cart crossing" if start_cart_crossing() else "Water blocks the cart. Place a bridge first.")

func cart_arrived() -> bool:
	return arrived and Vector2(cart.position.x,cart.position.z).is_equal_approx(Vector2(play.GOAL)+Vector2(0.5,0.5))

func _process(delta: float) -> void:
	hover.position = cell_position(hover_cell,0.06)
	for wheel in live_turbines:
		wheel.rotate_z(delta*2.1)
	if not cart_route.is_empty() and not arrived:
		cart_distance = minf(cart_distance+delta*4.0,float(cart_route.size()-1))
		var i := floori(cart_distance)
		var a := cart_route[i]
		var b := cart_route[mini(i+1,cart_route.size()-1)]
		var ka := DECK_Y if play.occupancy.get(a) == "bridge" else 0.0
		var kb := DECK_Y if play.occupancy.get(b) == "bridge" else 0.0
		cart.position = cell_position(a,0.30+ka).lerp(cell_position(b,0.30+kb),cart_distance-i)
		if i == cart_route.size()-1:
			arrived = true
			report("Cart reached the opposite bank.")

func reset_test_map() -> void:
	play.reset()
	for model in bridge_models.values() + hydro_models.values():
		model.hide()
		model.queue_free()
	bridge_models.clear()
	hydro_models.clear()
	live_turbines.clear()
	cart_route.clear()
	arrived = false
	cart.position = cell_position(play.START,0.39)
	select_mode("bridge")
