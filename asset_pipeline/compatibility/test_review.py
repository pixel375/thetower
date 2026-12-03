import tempfile, unittest
from pathlib import Path
from review import literal, expansion_live
class CompatibilityTests(unittest.TestCase):
    def test_read_literal_without_execution(self):
        with tempfile.TemporaryDirectory() as d:
            p=Path(d)/"main.py";p.write_text('GROUPS={"tower":"starter-projectile"}\nraise RuntimeError("never execute")\n')
            self.assertEqual(literal(p,"GROUPS"),{"tower":"starter-projectile"})
    def test_expansion_roster(self):
        self.assertEqual(expansion_live('expansion:building.TypeId is "coal-mine" or "smelter")','building.TypeId'),{"coal-mine","smelter"})
        with self.assertRaises(ValueError):expansion_live("no matching code","building.TypeId")
if __name__=="__main__":unittest.main()
