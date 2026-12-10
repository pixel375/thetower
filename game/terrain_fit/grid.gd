extends RefCounted

const SIDE := 8.0
const RADIUS := 4.0
const STEPS := 32
const CELL_EPS := 0.00001
const BANK_PROFILE := [-0.42, -0.18, 0.0] # bed, water, ground; draft elevations only

static func rotate_dir(v: Vector2, turns: int) -> Vector2:
	for i in range(posmod(turns, 4)):
		v = Vector2(-v.y, v.x)
	return v

static func plot_of(cell: Vector2i) -> Vector2i:
	return Vector2i(floori(cell.x / 16.0), floori(cell.y / 16.0))

static func world(local: Vector2, origin: Vector2, turns: int) -> Vector2:
	return origin + Vector2(4,4) + rotate_dir(local-Vector2(4,4), turns)

static func segment(bend: bool, origin: Vector2, turns: int, phase: float, half: float = 2.0) -> Dictionary:
	var sections: Array[PackedVector2Array] = []
	var frames: Array[Dictionary] = []
	var length := RADIUS*PI*0.5 if bend else SIDE
	for i in range(STEPS + 1):
		var t := i / float(STEPS)
		var theta := t * PI * 0.5
		var current := Vector2(cos(theta), sin(theta))
		# Use cardinal values exactly, not near-zero trig values, on shared edges.
		if i == 0: current = Vector2.RIGHT
		if i == STEPS: current = Vector2.DOWN
		# Right-hand ordering is the same at every world-facing join.
		var tangent := Vector2(current.y, current.x) if bend else Vector2.RIGHT
		var center := Vector2(SIDE - RADIUS * current.x, RADIUS * current.y) if bend else Vector2(SIDE*t, 4)
		# With flow east the right cross-section is +Z; with flow south it is -X.
		var axis := Vector2(-tangent.y, tangent.x)
		var row := PackedVector2Array()
		for d in [-half-1, -half, half, half+1]:
			row.append(world(center+axis*d, origin, turns))
		sections.append(row)
		frames.append({"points": row, "flow_dir": rotate_dir(tangent, turns), "phase": phase + t*length, "elevations": BANK_PROFILE})
	var wet := PackedVector2Array()
	for row in sections:
		wet.append(row[1])
	for i in range(sections.size()-1,-1,-1):
		wet.append(sections[i][2])
	return {"frames": frames, "length": length, "water": wet, "origin": origin, "turns": turns}

static func route() -> Array[Dictionary]:
	var out: Array[Dictionary] = []
	for x in [-8, 0, 8, 16]:
		out.append(segment(false, Vector2(x,0), 0, x+8.0))
	out.append(segment(true, Vector2(24,0), 3, 32.0))
	out.append(segment(false, Vector2(24,-8), 3, 32.0 + float(out.back().length)))
	return out

static func matches(first: Dictionary, second: Dictionary) -> bool:
	var a: Dictionary = first.frames.back()
	var b: Dictionary = second.frames.front()
	if not a.flow_dir.is_equal_approx(b.flow_dir) or not is_equal_approx(a.phase,b.phase) or a.elevations != b.elevations:
		return false
	for p in range(4):
		if a.points[p] != b.points[p]:
			return false
	return true

static func area(poly: PackedVector2Array) -> float:
	var acc := 0.0
	for i in range(poly.size()):
		acc += poly[i].cross(poly[(i+1)%poly.size()])
	return absf(acc) * 0.5

static func wet_area(path: Array, cell: Vector2i) -> float:
	var p := Vector2(cell)
	var square := PackedVector2Array([p, p+Vector2.RIGHT, p+Vector2.ONE, p+Vector2.DOWN])
	var total := 0.0
	for piece in path:
		for overlap: PackedVector2Array in Geometry2D.intersect_polygons(piece.water, square):
			total += area(overlap)
	return total

static func bridge_clearance(path: Array, crossing: Rect2i) -> bool:
	if crossing.size.x < 1 or crossing.size.y < 3:
		return false
	for x in range(crossing.position.x, crossing.end.x):
		for z in range(crossing.position.y, crossing.end.y):
			var area_wet := wet_area(path, Vector2i(x,z))
			if z == crossing.position.y or z == crossing.end.y-1:
				if area_wet > CELL_EPS: return false
			elif area_wet < 1.0-CELL_EPS: return false
	return true

static func hydro_clearance(path: Array, fixture: Rect2i) -> bool:
	if fixture.size.x < 1 or fixture.size.y < 1:
		return false
	for x in range(fixture.position.x, fixture.end.x):
		if wet_area(path, Vector2i(x,fixture.position.y-1)) < 1.0-CELL_EPS and wet_area(path, Vector2i(x,fixture.end.y)) < 1.0-CELL_EPS:
			return false # preserve one full wet bypass cell on this straight test reach
		for z in range(fixture.position.y, fixture.end.y):
			if wet_area(path,Vector2i(x,z)) < 1.0-CELL_EPS:
				return false
	return true
