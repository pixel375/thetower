"""Negative tests use synthetic fixtures only; never mutate installed art."""
import copy
import json
import struct
import unittest
from pathlib import Path
import tempfile
from unittest.mock import patch
import cache
from glb import inspect
from ledger import summarize,validate_event,identity

def fixture():
    return {"asset":{"version":"2.0"},"buffers":[{"byteLength":36}],
        "bufferViews":[{"buffer":0,"byteLength":36}],
        "accessors":[{"bufferView":0,"componentType":5126,"count":3,"type":"VEC3"}],
        "meshes":[{"primitives":[{"attributes":{"POSITION":0}}]}],
        "nodes":[{"mesh":0}],"scenes":[{"nodes":[0]}],"scene":0}

def encode(data):
    raw=json.dumps(data).encode();raw+=b" "*((-len(raw))%4)
    binary=b"\0"*36
    body=struct.pack("<II",len(raw),0x4e4f534a)+raw+struct.pack("<II",len(binary),0x004e4942)+binary
    return struct.pack("<4sII",b"glTF",2,len(body)+12)+body

class Structure(unittest.TestCase):
    def test_valid(self):
        self.assertEqual(inspect(encode(fixture()))["triangles"],1)
    def test_bad_header(self):
        with self.assertRaises(ValueError):inspect(b"bad"+encode(fixture())[3:])
    def test_truncated(self):
        with self.assertRaises(ValueError):inspect(encode(fixture())[:-1])
    def test_external_buffer(self):
        data=fixture();data["buffers"][0]["uri"]="external.bin"
        with self.assertRaises(ValueError):inspect(encode(data))
    def test_out_of_bounds_accessor(self):
        data=fixture();data["accessors"][0]["count"]=6
        with self.assertRaises(ValueError):inspect(encode(data))
    def test_out_of_bounds_view(self):
        data=fixture();data["bufferViews"][0]["byteLength"]=40
        with self.assertRaises(ValueError):inspect(encode(data))
    def test_bad_mesh(self):
        data=fixture();data["nodes"][0]["mesh"]=99
        with self.assertRaises(ValueError):inspect(encode(data))
    def test_cycle(self):
        data=fixture();data["nodes"][0]["children"]=[0]
        with self.assertRaises(ValueError):inspect(encode(data))
    def test_huge_accessor(self):
        data=fixture();data["accessors"][0]["count"]=10**12
        with self.assertRaises(ValueError):inspect(encode(data))
    def test_invalid_animation(self):
        data=fixture();data["animations"]=[{"name":"Idle","samplers":[],"channels":[{"sampler":0,"target":{"node":0,"path":"translation"}}]}]
        with self.assertRaises(ValueError):inspect(encode(data))

class Ledger(unittest.TestCase):
    def setUp(self):
        self.row={"asset_id":"ref01_starter_A","catalog":"reference-catalog","generation":"a"*64,
            "source_revision":"b"*40,"glb_sha256":"c"*64,"source_sha256":"d"*64}
        self.event={"schema":1,"identity":identity(self.row),"decision":"prototype-accepted",
            "reviewer":"Synthetic test","date_utc":"2026-12-02T00:00:00+00:00","notes":"Fixture only",
            "scope":"prototype","release_art_approval":False}
    def test_exact(self):
        validate_event(self.event)
        result=summarize({"assets":[self.row]},[self.event])
        self.assertEqual(result["assets"][0]["decision"],"prototype-accepted")
        self.assertFalse(result["release_ready"])
    def test_stale(self):
        modified=dict(self.row,glb_sha256="e"*64)
        self.assertEqual(summarize({"assets":[modified]},[self.event])["assets"][0]["decision"],"review-required")
    def test_changed_source(self):
        modified=dict(self.row,source_sha256="f"*64)
        self.assertEqual(summarize({"assets":[modified]},[self.event])["assets"][0]["decision"],"review-required")
    def test_conflict(self):
        other=dict(self.event,decision="rejected")
        self.assertEqual(summarize({"assets":[self.row]},[self.event,other])["assets"][0]["decision"],"review-required")
    def test_release_rejected(self):
        with self.assertRaises(ValueError):validate_event(dict(self.event,release_art_approval=True))
    def test_missing_notes(self):
        with self.assertRaises(ValueError):validate_event(dict(self.event,notes=" "))

class AssetCache(unittest.TestCase):
    def setUp(self):
        self.temp=tempfile.TemporaryDirectory()
        self.addCleanup(self.temp.cleanup)
        self.root=Path(self.temp.name).resolve()
        self.src=self.root/"source";self.src.mkdir()
        self.dest=self.root/"restored";self.dest.mkdir()
        self.cache=self.root/"cache"
        self.asset="test_asset";self.recipe={"generator":"v1"}
        self.views={"icon32":32}
        for name in cache.files_for(self.asset,self.views):
            p=self.src/name;p.parent.mkdir(parents=True,exist_ok=True)
            p.write_bytes(name.encode())
    def save(self):
        with patch.object(cache,"RESERVE",0):
            self.assertTrue(cache.store(self.cache,self.asset,self.recipe,self.views,self.src))
    def test_cache_round_trip(self):
        self.save()
        self.assertTrue(cache.restore(self.cache,self.asset,self.recipe,self.views,self.dest))
        self.assertEqual(cache.read_payload(self.src,cache.files_for(self.asset,self.views)),cache.read_payload(self.dest,cache.files_for(self.asset,self.views)))
        (self.dest/(self.asset+".glb")).write_bytes(b"changed")
        self.assertTrue(cache.restore(self.cache,self.asset,self.recipe,self.views,self.dest))
        self.assertEqual((self.dest/(self.asset+".glb")).read_bytes(),(self.src/(self.asset+".glb")).read_bytes())
    def test_cache_invalidation(self):
        self.save()
        self.assertFalse(cache.restore(self.cache,self.asset,{"generator":"v2"},self.views,self.dest))
    def test_cache_corruption(self):
        self.save()
        p=self.cache/cache.key_for(self.asset,self.recipe)/(self.asset+".glb")
        p.write_bytes(b"corrupt")
        self.assertFalse(cache.restore(self.cache,self.asset,self.recipe,self.views,self.dest))
        self.assertEqual(list(self.dest.iterdir()),[])
    def test_cache_budget(self):
        with patch.object(cache,"LIMIT",1):
            self.assertFalse(cache.store(self.cache,self.asset,self.recipe,self.views,self.src))
    def test_unsafe_name(self):
        with self.assertRaises(ValueError):
            cache.files_for("../unsafe",self.views)

if __name__=="__main__":unittest.main(verbosity=2)
