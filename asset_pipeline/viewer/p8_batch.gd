extends RefCounted
# Exact reviewed P8 generations, no dependency on mutable current pointers.
# Atomic all-or-nothing batch, no writes to game or user files.
const PINS = [["p8-starter-catalog","9d34f686b99ad286034dbd871d1837d81f9337e681e5c2dd84770d37e6a569ce",["starter_A","starter_B"],"tower"],["p8-tower-family-catalog","9965a3193a831a63cfeece516b8bd998beda398c8e5e26d0bb56bd9b107e1a08",["heavy-ballista","slowing-tower","anti-air-tower"],"tower"],["p8-environment-catalog","c007441952091f564e74580d924b20dd14f8c11ab22f36ea31a800f0e2345979",["entrance","rock","border"],"environment"],["p8-landmark-catalog","2c8068c81c754c7ada3b9614c21d2d585df7df5f21b42f9dbba457e2e95d602f",["hq","hq-t2","hq-t3","hq-t4","tower-research","commanders"],"settlement"],["p8-industry-catalog","02ec13ff7eb15819538c761658cdc10bae78878b0d8252afa94ef7ee22332c69",["lumber","quarry","copper-mine","iron-mine","coal-mine","oil-pump","workshop","stone-processing-plant"],"settlement"],["p8-power-catalog","038776ca4ef7dcf7a4f0265ae1e1a15fae26d797ad5a354c3b9de8d5be50d494",["raw-warehouse","crafted-warehouse","liquid-storage-tank","smelter","oil-refinery","manufacturing-plant","basic-generator","oil-power-plant","solar-panel-station"],"settlement"],["p8-unit-catalog","5b0f8e6a8363997b1b8709a9a6a9188241c2a9d410b627c768348648a25a6d7e",["scout","guard","mini-guardian","final-guardian","winged-scout","swift-flier","starter-commander"],"enemy"]]
const COUNT = 38
const P10_PINS = [["p10-starter-catalog","c9b8fda9f21737dbb311eaa82bd3f189526ad626b0007636f17f3f66b930d2ca",["starter_A","starter_B"],"tower"],["p10-tower-family-catalog","e4fa32b42fbf1d435a1cccc1a0b42a9fee917d34f9e809fedd56642512528c27",["heavy-ballista","slowing-tower","anti-air-tower"],"tower"],["p10-environment-catalog","80d74430650be9d9f9c4fd9be5b1c18967ad5e80acac994980a825955985647e",["entrance","rock","border"],"environment"],["p10-landmark-catalog","54257af32030e2e67226278e09748464c9f2e5f669c0a591d5b270016489e4ea",["hq","hq-t2","hq-t3","hq-t4","tower-research","commanders"],"settlement"],["p10-industry-catalog","aa11ee823cbc078dfded3d99a4224e9312f9f055d3a2f49f88d802a488b5aae0",["lumber","quarry","copper-mine","iron-mine","coal-mine","oil-pump","workshop","stone-processing-plant"],"settlement"],["p10-power-catalog","0b7426b45bd746f44294f5ea1734da159191fbcafcbfd416bb457d549790ff07",["raw-warehouse","crafted-warehouse","liquid-storage-tank","smelter","oil-refinery","manufacturing-plant","basic-generator","oil-power-plant","solar-panel-station"],"settlement"],["p10-unit-catalog","208c5ddccc9c9d3137614f2775163365a47a1ccfcabb16083d6e06eaf8c37d1f",["scout","guard","mini-guardian","final-guardian","winged-scout","swift-flier","starter-commander"],"enemy"]]
const P10_COUNT = 38
const MAX_GLB = 32 * 1024 * 1024

static func load_batch() -> Array:
	return _load(PINS,COUNT,"P8")

static func load_p10_batch() -> Array:
	return _load(P10_PINS,P10_COUNT,"P10")

static func _load(pins: Array, count: int, prefix: String) -> Array:
	var cache := OS.get_environment("TOWER_BUILD_CACHE")
	if cache.is_empty():
		var home := OS.get_environment("HOME")
		if home.is_empty():
			return []
		cache = home.path_join("tower-build-cache")
	var rows: Array = []
	var seen := {}
	var hex := RegEx.new()
	hex.compile("^[0-9a-f]{64}$")
	for pin in pins:
		var gen: String = cache.path_join(pin[0]).path_join("generations").path_join(pin[1])
		var file := FileAccess.open(gen.path_join("manifest.json"), FileAccess.READ)
		if file == null or file.get_length() > 1048576:
			return []
		var manifest: Variant = JSON.parse_string(file.get_as_text())
		file.close()
		if not manifest is Dictionary or manifest.get("schema") != 1 or manifest.get("generation") != pin[1]:
			return []
		var entries: Variant = manifest.get("models")
		if not entries is Array or entries.size() != pin[2].size():
			return []
		for i in range(entries.size()):
			var entry: Variant = entries[i]
			var id: String = pin[2][i]
			var filename := "p8_" + id + ".glb"
			if not entry is Dictionary or entry.get("file") != filename or seen.has(id):
				return []
			var sha: Variant = entry.get("sha256")
			var clips: Variant = entry.get("animations")
			if not sha is String or hex.search(sha) == null or not clips is Array:
				return []
			for clip in clips:
				if not clip is String:
					return []
			var path := gen.path_join("models").path_join(filename)
			var model := FileAccess.open(path, FileAccess.READ)
			if model == null or model.get_length() < 20 or model.get_length() > MAX_GLB or model.get_length() != entry.get("bytes"):
				return []
			model.close()
			if FileAccess.get_sha256(path) != sha:
				return []
			seen[id] = true
			var title := id.replace("-"," ").capitalize()
			if id == "starter_A":
				title = "Starter A - Open timber"
			elif id == "starter_B":
				title = "Starter B - Masonry"
			rows.append({"id":id,"path":path,"title":prefix+" / "+str(pin[3]).capitalize()+" / "+title,"clips":clips,"sha256":sha})
	if rows.size() != count:
		return []
	return rows
