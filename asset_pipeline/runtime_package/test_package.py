import unittest
from package import runtime_path, safe_relative, package_manifest, identity

class PackageTests(unittest.TestCase):
    def test_stable_paths(self):
        self.assertEqual(runtime_path("building.hq.model.t4",".glb"),"models/building/hq.t4.glb")
        self.assertEqual(runtime_path("effect.burning.sprite",".png"),"effects/effect/burning/atlas.png")
        self.assertEqual(runtime_path("audio.victory.music",".wav"),"music/audio/victory.wav")
        self.assertNotEqual(runtime_path("audio.victory.music",".wav"),runtime_path("audio.victory.sound",".wav"))
    def test_reject_unsafe_paths(self):
        for path in ("/etc/passwd","../x","models/../x","models//x","models/./x","models\\x","x/"):
            with self.subTest(path=path):
                with self.assertRaises(ValueError):safe_relative(path)
        for asset,suffix in (("building.hq.model",".wav"),("building../hq.model",".glb"),("building.hq.model","/a.glb")):
            with self.assertRaises(ValueError):runtime_path(asset,suffix)
    def test_identity_stable_and_content_sensitive(self):
        self.assertEqual(package_manifest({"x":1,"y":2})["generation"],identity({"y":2,"x":1}))
        self.assertNotEqual(identity({"x":1}),identity({"x":2}))
if __name__=="__main__":unittest.main()
