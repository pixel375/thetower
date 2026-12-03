import unittest
from playtest_subset import select
class SelectionTests(unittest.TestCase):
    def fixture(self):
        m="building.hq.model";i="building.hq.icon";x="resource.wood.icon"
        row={"model":m,"icon":i,"model_file":"hq.glb","icon_file":"hq.png"}
        manifest={"assets":{m:{"file":"hq.glb"},i:{"file":"hq.png"},x:{"file":"wood.svg"},"audio.victory.music":{"file":"victory.wav"}},"legacy_gameplay_bindings":{"settlement/hq":row,"settlement/expedition-hq":row}}
        compat={"prototype_only":True,"automatic_activation":False,"p0_bindings":manifest["legacy_gameplay_bindings"],"unmapped_materials":{},"live_expansion":[],"expansion":{},"material_icons":{"wood":{"icon":x,"file":"wood.svg"}}}
        return manifest,compat
    def test_alias_dedup_and_music_excluded(self):
        m,c=self.fixture();assets,bindings=select(m,c)
        self.assertEqual(len(assets),3);self.assertEqual(len(bindings),2)
        self.assertNotIn("audio.victory.music",assets)
    def test_unmapped_material_fails(self):
        m,c=self.fixture();c["unmapped_materials"]={"new":"missing"}
        with self.assertRaises(ValueError):select(m,c)
    def test_path_drift_fails(self):
        m,c=self.fixture();c["material_icons"]["wood"]["file"]="wrong.svg"
        with self.assertRaises(ValueError):select(m,c)
if __name__=="__main__":unittest.main()
