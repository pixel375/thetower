"""Fail closed when a performance report overstates graphics evidence."""
import argparse
import json
from pathlib import Path
import re

def validate(data,headless):
    assert data["schema"]==1 and data["kind"]=="reference-render-benchmark"
    assert data["release_certification"] is False
    assert len(data["assets"])==6
    for asset in data["assets"]:
        assert re.fullmatch("[0-9a-f]{64}",asset["generation"])
        assert re.fullmatch("[0-9a-f]{64}",asset["sha256"])
    assert [r["instances"] for r in data["rows"]]==[100,300,1000]
    if data.get("benchmark_revision") in (2,3):
        assert data["render_mode"] in ("original","static-batched")
        assert (data["render_target_width"],data["render_target_height"]) in ((1280,800),(1920,1080))
        assert data["requested_window_size"]==f'{data["render_target_width"]}x{data["render_target_height"]}'
        for row in data["rows"]:
            assert row["model_count"]==row["instances"]
            assert row["batched_mesh_instances"]+row["unbatched_mesh_instances"]==row["mesh_instances"]
            if data["render_mode"]=="static-batched":
                assert 0<row["batch_nodes"]<row["batched_mesh_instances"]
                if data["animations"]:assert row["unbatched_mesh_instances"]>0
            else:assert row["batch_nodes"]==row["batched_mesh_instances"]==0
    if data.get("benchmark_revision")==3:
        assert data["geometry_mode"] in ("lod0","lod1","lod2")
        for a in data["assets"]:
            if data["geometry_mode"]!="lod0":
                assert re.fullmatch("[0-9a-f]{64}",a["lod_sha256"])
                assert re.fullmatch("[0-9a-f]{64}",a["lod_generation"])
            else:assert "lod_sha256" not in a
    fields=("frame_ms_p50","frame_ms_p95","frame_ms_p99","draw_calls_p50","rendered_objects_p50","rendered_primitives_p50","video_memory_bytes")
    for row in data["rows"]:
        assert row["mesh_instances"]>=row["instances"]
        assert row["material_surfaces"]>=row["mesh_instances"]
        assert row["source_triangles"]>0
        assert row["population_build_ms"]>=0
        assert row["animation_players"]>0 if data["animations"] else row["animation_players"]==0
        if headless:
            assert data["headless"] and data["smoke"] and not data["graphics_measurement"]
            assert row["sample_frames"]==8 and all(row[k] is None for k in fields)
        else:
            assert not data["headless"] and not data["smoke"] and data["graphics_measurement"]
            assert row["sample_frames"]==300 and 0<row["frame_ms_p50"]<=row["frame_ms_p95"]<=row["frame_ms_p99"]
            assert row["draw_calls_p50"]>0 and row["rendered_objects_p50"]>0
    return True

if __name__=="__main__":
    p=argparse.ArgumentParser()
    p.add_argument("path",type=Path);p.add_argument("--headless",action="store_true")
    a=p.parse_args();validate(json.loads(a.path.read_text()),a.headless)
    print("PERFORMANCE_REPORT_OK headless="+str(a.headless).lower()+" count=3")
