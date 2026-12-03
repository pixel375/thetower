import tempfile, unittest, wave
from pathlib import Path
from consolidated import png_dimensions, svg_check, audio_check
class AuditTests(unittest.TestCase):
    def test_wrong_png_rejected(self):
        with tempfile.TemporaryDirectory() as d:
            p=Path(d)/"x.png";p.write_bytes(b"not a png")
            with self.assertRaises(ValueError):png_dimensions(p)
    def test_svg_external_reference_rejected(self):
        with tempfile.TemporaryDirectory() as d:
            p=Path(d)/"x.svg";p.write_text('<svg xmlns="http://www.w3.org/2000/svg" width="64" height="64"><path href="https://example.com/x"/></svg>')
            with self.assertRaises(ValueError):svg_check(p)
    def test_audio_metadata_mismatch_rejected(self):
        with tempfile.TemporaryDirectory() as d:
            p=Path(d)/"x.wav"
            with wave.open(str(p),"wb") as w:
                w.setnchannels(1);w.setsampwidth(2);w.setframerate(44100);w.writeframes(bytes(200))
            row=dict(channels=1,frames=99,sample_rate=44100,format="pcm16",loop=False)
            with self.assertRaises(ValueError):audio_check(p,row,"sound")
            row["frames"]=100
            self.assertAlmostEqual(audio_check(p,row,"sound"),100/44100)
if __name__=="__main__":unittest.main()
