extends RefCounted

const Grid = preload("res://terrain_fit/grid.gd")
const BOUNDS := Rect2i(-8,-8,40,16)
const START := Vector2i(13,0)
const GOAL := Vector2i(13,7)
const BRIDGE_Z := 3
const DIRECTIONS := [Vector2i.UP,Vector2i.LEFT,Vector2i.RIGHT,Vector2i.DOWN]
var river: Array[Dictionary] = Grid.route()
var wet: Dictionary = {}
var bridges: Dictionary = {}
var turbines: Dictionary = {}
var occupancy: Dictionary = {}

func _init() -> void:
	for x in range(BOUNDS.position.x, BOUNDS.end.x):
		for z in range(BOUNDS.position.y, BOUNDS.end.y):
			var cell := Vector2i(x,z)
			var fraction := Grid.wet_area(river,cell)
			if fraction > Grid.CELL_EPS:
				wet[cell] = fraction

func is_wet(cell: Vector2i) -> bool:
	return wet.has(cell)

func can_build_land(cell: Vector2i) -> bool:
	return BOUNDS.has_point(cell) and not is_wet(cell) and not occupancy.has(cell)

func is_walkable(cell: Vector2i) -> bool:
	return BOUNDS.has_point(cell) and (occupancy.get(cell) == "bridge" or (not is_wet(cell) and not occupancy.has(cell)))

func span(anchor: Vector2i) -> Rect2i:
	return Rect2i(Vector2i(anchor.x,1),Vector2i(1,6))

func hydro_box(anchor: Vector2i) -> Rect2i:
	return Rect2i(anchor,Vector2i(2,2))

func available(box: Rect2i) -> bool:
	if not BOUNDS.encloses(box):
		return false
	for x in range(box.position.x,box.end.x):
		for z in range(box.position.y,box.end.y):
			if occupancy.has(Vector2i(x,z)):
				return false
	return true

func add_bridge(anchor: Vector2i) -> bool:
	var box := span(anchor)
	if anchor.y != BRIDGE_Z or not available(box) or not Grid.bridge_clearance(river,box):
		return false
	bridges[anchor] = box
	reserve(box,"bridge")
	return true

func add_hydro(anchor: Vector2i) -> bool:
	var box := hydro_box(anchor)
	if not available(box) or not Grid.hydro_clearance(river,box):
		return false
	# Multiple turbines must not collectively occupy the otherwise clear bypass.
	for x in range(box.position.x,box.end.x):
		var north := Vector2i(x,box.position.y-1)
		var south := Vector2i(x,box.end.y)
		if not ((wet.get(north,0.0) >= 1.0-Grid.CELL_EPS and not occupancy.has(north))
			or (wet.get(south,0.0) >= 1.0-Grid.CELL_EPS and not occupancy.has(south))):
			return false
	turbines[anchor] = box
	reserve(box,"hydro")
	return true

func reserve(box: Rect2i, kind: String) -> void:
	for x in range(box.position.x,box.end.x):
		for z in range(box.position.y,box.end.y):
			occupancy[Vector2i(x,z)] = kind

func hydro_output() -> int:
	return 20 * turbines.size() # Fixture only; not connected to settlement power.

func route() -> Array[Vector2i]:
	var out: Array[Vector2i] = []
	var seen := {START: START}
	var queue: Array[Vector2i] = [START]
	var cursor := 0
	while cursor < queue.size():
		var cell := queue[cursor]
		if cell == GOAL:
			while cell != START:
				out.push_front(cell)
				cell = seen[cell]
			out.push_front(START)
			break
		for direction: Vector2i in DIRECTIONS:
			var next := cell + direction
			if not seen.has(next) and is_walkable(next):
				seen[next] = cell
				queue.append(next)
		cursor += 1
	return out

func reset() -> void:
	bridges.clear()
	turbines.clear()
	occupancy.clear()
