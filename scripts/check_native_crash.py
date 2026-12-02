"""Kill a disposable headless exported game after a completed wave checkpoint."""
import pathlib
import subprocess
import sys
import time

binary = pathlib.Path(sys.argv[1]).resolve()
root = pathlib.Path(sys.argv[2]).resolve()
qa_id = sys.argv[3] + "-crash"
root.mkdir(parents=True, exist_ok=True)
def cmd(phase, log):
    return [str(binary), "--headless", "--log-file", str(log),
            "--", "--persistence-qa=" + phase, "--persistence-id=" + qa_id]
seed = root / ("tower-crash-seed-" + qa_id + ".log")
resume = root / ("tower-crash-resume-" + qa_id + ".log")
with subprocess.Popen(cmd("crash-seed", seed), stdout=subprocess.DEVNULL,
                      stderr=subprocess.DEVNULL) as process:
    try:
        deadline = time.monotonic() + 30
        while time.monotonic() < deadline:
            if process.poll() is not None:
                raise RuntimeError("Crash fixture exited before forced termination")
            if seed.exists() and "TOWER_PERSISTENCE_CRASH_READY" in seed.read_text(errors="replace"):
                break
            time.sleep(0.1)
        else:
            raise RuntimeError("Crash fixture did not reach checkpoint")
    finally:
        if process.poll() is None:
            process.kill()
        process.wait(timeout=10)
result = subprocess.run(cmd("crash-resume", resume), timeout=30)
if result.returncode or not resume.exists() or "TOWER_PERSISTENCE_CRASH-RESUME_OK" not in resume.read_text(errors="replace"):
    if resume.exists():
        print(resume.read_text(errors="replace"))
    raise RuntimeError("Forced termination recovery failed")
print("TOWER_NATIVE_CRASH_RECOVERY_OK")
