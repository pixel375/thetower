import unittest
from fit import fit
class FitTests(unittest.TestCase):
    def test_tall_model_gains_footprint(self):
        p=fit((1,2,1),.94,1.4,.98,1.75)
        self.assertGreater(p["proposed_scale"],p["old_scale"])
        self.assertLessEqual(p["proposed_dimensions"][0],.98)
    def test_yaw_envelope_caps_scale(self):
        p=fit((1,1,1),1.1,1.5,1.1,1.9,(.7,.6))
        self.assertAlmostEqual(p["proposed_max_yaw_width"],1.1)
        self.assertTrue(p["needs_geometry_review"])
    def test_narrow_geometry_flag(self):
        self.assertTrue(fit((1,1,.2),.94,1.4,.98,1.75)["needs_geometry_review"])
    def test_invalid_dimensions(self):
        with self.assertRaises(ValueError):fit((0,1,1),1,1,1,1)
if __name__=="__main__":unittest.main()
