import tempfile, unittest
from pathlib import Path
from review import literal, expansion_live, generator_ids
class CompatibilityTests(unittest.TestCase):
    def test_read_literal_without_execution(self):
        with tempfile.TemporaryDirectory() as d:
            p=Path(d)/"main.py";p.write_text('GROUPS={"tower":"starter-projectile"}\nraise RuntimeError("never execute")\n')
            self.assertEqual(literal(p,"GROUPS"),{"tower":"starter-projectile"})
    def test_expansion_roster(self):
        self.assertEqual(expansion_live('expansion:building.TypeId is "coal-mine" or "smelter")','building.TypeId'),{"coal-mine","smelter"})
        with self.assertRaises(ValueError):expansion_live("no matching code","building.TypeId")
    def test_generator_predicate(self):
        view='expansion:SettlementSession.Definition(building.TypeId).IsGenerator || building.TypeId is "coal-mine" or "smelter"'
        core='public bool IsGenerator => Id is BasicGeneratorId or OilGeneratorId or SolarGeneratorId;\npublic const string BasicGeneratorId="basic-generator";\npublic const string OilGeneratorId="oil-power-plant", SolarGeneratorId="solar-panel-station";'
        self.assertEqual(expansion_live(view,"building.TypeId"),{"coal-mine","smelter"})
        self.assertEqual(generator_ids(view,core),{"basic-generator","oil-power-plant","solar-panel-station"})
        with self.assertRaises(ValueError):generator_ids(view,core.replace("solar-panel-station","unknown"))
if __name__=="__main__":unittest.main()
