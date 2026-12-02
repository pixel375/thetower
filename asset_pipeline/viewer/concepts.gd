extends RefCounted
# Actual 3D primitive-mesh experiments, not Blender exports or production art.
const FAMILIES = ["Arrow tower", "Headquarters", "Wood extraction", "Stone mine", "Warehouse", "Enemy scout", "Resource deposit"]
const STYLES = ["A · Crafted", "B · Geometric", "C · Frontier", "D · Retro-future"]
const TECH = ["Primitive", "Mechanical", "Industrial", "Robotic", "Experimental"]
const PALETTES = [
	["b88650","90958c","708c60","e5d6b7","397c85","e5a345"],
	["b76d49","3d4852","4e766b","d6b55b","b9c9d3","d6b55b"],
	["b07c58","61727a","75865a","bc8456","51a7a0","d8bd75"],
	["c47654","35445c","82917a","e6d8b6","63bcca","e8ac52"]
]
var materials: Array[StandardMaterial3D] = []
var style := 0
var detail := 0

func _mat(index: int) -> StandardMaterial3D:
	return materials[index]

func box(parent: Node3D, p: Vector3, s: Vector3, mat: int, rot := Vector3.ZERO) -> MeshInstance3D:
	var mesh := BoxMesh.new()
	mesh.size = s
	return _part(parent, mesh, p, mat, rot)

func cyl(parent: Node3D, p: Vector3, radius: float, height: float, mat: int, rot := Vector3.ZERO, top := -1.0) -> MeshInstance3D:
	var mesh := CylinderMesh.new()
	mesh.bottom_radius = radius
	mesh.top_radius = radius if top < 0.0 else top
	mesh.height = height
	mesh.radial_segments = 6 if style == 1 or detail == 2 else (10 if detail == 1 else 16)
	mesh.rings = 0
	return _part(parent, mesh, p, mat, rot)

func _part(parent: Node3D, mesh: Mesh, p: Vector3, mat: int, rot: Vector3) -> MeshInstance3D:
	var node := MeshInstance3D.new()
	node.mesh = mesh
	node.material_override = _mat(mat)
	parent.add_child(node)
	node.position = p
	node.rotation_degrees = rot
	return node

func _roof(parent: Node3D, y: float, width: float, depth: float, mat: int) -> void:
	# Two sloping solid panels; distinct candidate roof profiles.
	var slope := 22.0 if style == 1 else (38.0 if style == 2 else 29.0)
	var rise := width * 0.25 * tan(deg_to_rad(slope))
	for side in [-1, 1]:
		box(parent, Vector3(side * width * 0.25, y + rise, 0), Vector3(width * 0.56 / cos(deg_to_rad(slope)), 0.13, depth), mat, Vector3(0,0,-side*slope))

func build(family: int, candidate: int, technology: int, lod: int) -> Node3D:
	style = clampi(candidate,0,3)
	detail = clampi(lod,0,2)
	materials.clear()
	for hex in PALETTES[style]:
		var m := StandardMaterial3D.new()
		m.albedo_color = Color(hex)
		m.roughness = 0.85
		materials.append(m)
	var root := Node3D.new()
	root.name = "Concept"
	var tech := clampi(technology,0,4)
	var body := 0 if tech < 2 else 4
	var trim := 3 if tech < 3 else 5
	if family == 0:
		box(root,Vector3(0,0.12,0),Vector3(2.0,0.24,2.0),1)
		if tech < 2:
			for x in [-0.65,0.65]:
				for z in [-0.65,0.65]:
					box(root,Vector3(x,1.05,z),Vector3(0.23,1.9,0.23),body)
			if detail < 2:
				for z in [-0.66,0.66]:
					box(root,Vector3(0,1.0,z),Vector3(0.16,1.9,0.12),body,Vector3(0,0,38))
					box(root,Vector3(0,1.0,z),Vector3(0.16,1.9,0.12),body,Vector3(0,0,-38))
			box(root,Vector3(0,2.0,0),Vector3(1.85,0.25,1.85),0)
		else:
			cyl(root,Vector3(0,1.0,0),0.78,1.6,body,Vector3.ZERO,0.5)
			box(root,Vector3(0,1.8,0),Vector3(1.65,0.28,1.65),1)
		var mount := Node3D.new()
		mount.name = "Moving"
		root.add_child(mount)
		mount.position.y = 2.24 if tech < 2 else 2.03
		if tech == 0:
			box(mount,Vector3(0,0.15,0),Vector3(0.32,0.3,1.15),1)
			for side in [-1,1]:
				box(mount,Vector3(side*0.45,0.2,-0.32),Vector3(0.95,0.13,0.13),0,Vector3(0,side*20,0))
			box(mount,Vector3(0,0.23,-0.55),Vector3(0.06,0.06,0.9),3)
		else:
			cyl(mount,Vector3(0,0.2,0),0.45,0.35,trim)
			box(mount,Vector3(0,0.34,-0.25),Vector3(0.85,0.55,0.85),body)
			cyl(mount,Vector3(0,0.35,-0.91),0.13 + tech*0.025,1.2,1,Vector3(90,0,0))
			if tech >= 3:
				box(mount,Vector3(0,0.62,-0.28),Vector3(0.7,0.12,0.6),5)
	elif family == 1 or family == 4:
		var w := 2.6 if family == 1 else 2.2
		box(root,Vector3(0,0.13,0),Vector3(w+0.3,0.26,2.5),1)
		box(root,Vector3(0,0.9,0),Vector3(w,1.5,2.15),body)
		box(root,Vector3(0,0.63,1.09),Vector3(0.65,0.95,0.09),1)
		if detail < 2:
			for x in [-w*0.4,w*0.4]:
				box(root,Vector3(x,1.2,1.1),Vector3(0.32,0.42,0.1),trim)
		if tech < 2:
			_roof(root,1.68,w+0.35,2.5,3 if style == 3 else 0)
		else:
			box(root,Vector3(0,1.76,0),Vector3(w+0.2,0.3,2.35),1)
			box(root,Vector3(0,2.02,-0.3),Vector3(w*0.65,0.22,1.1),trim)
		if family == 1:
			box(root,Vector3(0,2.1,-0.5),Vector3(0.75,1.0,0.75),body)
			cyl(root,Vector3(0,2.7,-0.5),0.55,0.42,trim,Vector3.ZERO,0.10)
	elif family == 2 or family == 3:
		box(root,Vector3(0,0.12,0),Vector3(2.7,0.24,2.3),1)
		for x in [-0.9,0.9]:
			box(root,Vector3(x,0.88,0),Vector3(0.24,1.5,0.24),body)
		box(root,Vector3(0,1.62,0),Vector3(2.2,0.25,0.35),body)
		var wheel := Node3D.new()
		wheel.name = "Moving"
		root.add_child(wheel)
		wheel.position = Vector3(0,0.95,0.4)
		cyl(wheel,Vector3.ZERO,0.64,0.22,trim,Vector3(90,0,0))
		if detail < 2:
			for i in range(6):
				box(wheel,Vector3.ZERO,Vector3(0.1,1.17,0.28),1,Vector3(0,0,i*30))
		if family == 2:
			for i in range(3):
				cyl(root,Vector3(-0.65+i*0.65,0.36,0.83),0.22,0.85,0,Vector3(90,0,0))
		else:
			for i in range(3):
				box(root,Vector3(-0.6+i*0.6,0.35,0.82),Vector3(0.48,0.42,0.5),1,Vector3(12,i*28,15))
		if tech >= 2:
			box(root,Vector3(0.94,0.55,-0.55),Vector3(0.6,0.7,0.7),4)
	elif family == 5:
		cyl(root,Vector3(0,0.52,0),0.52,0.48,body,Vector3.ZERO,0.35)
		box(root,Vector3(0,0.52,-0.25),Vector3(0.65,0.38,0.68),trim)
		for x in [-0.45,0.45]:
			box(root,Vector3(x,0.22,0),Vector3(0.26,0.32,1.1),1)
		if tech >= 3:
			box(root,Vector3(0,0.85,0),Vector3(0.43,0.15,0.56),5)
	else:
		for i in range(5 if detail < 2 else 3):
			var angle := i * TAU / 5.0
			cyl(root,Vector3(cos(angle)*0.55,0.33+0.06*i,sin(angle)*0.55),0.42,0.6+0.12*i,1 if i%2==0 else trim,Vector3(10,i*30,12),0.16)
	return root
