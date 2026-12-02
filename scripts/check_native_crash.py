"""Kill a disposable headless exported game after a completed wave checkpoint."""
import os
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
output = root / ("tower-crash-output-" + qa_id + ".log")
ready = root / ("tower-crash-" + qa_id + ".ready")
if ready.exists():
    raise RuntimeError("Unexpected existing crash readiness file")
env = dict(os.environ, TOWER_QA_CRASH_READY=str(ready))
try:
    with output.open("wb") as console, subprocess.Popen(
        cmd("crash-seed", seed), stdout=console, stderr=subprocess.STDOUT, env=env
    ) as process:
        try:
            deadline = time.monotonic() + 30
            while time.monotonic() < deadline:
                if process.poll() is not None:
                    raise RuntimeError("Crash fixture exited before forced termination: " + str(process.returncode))
                if ready.exists() and ready.read_bytes() == qa_id.encode("ascii"):
                    break
                time.sleep(0.1)
            else:
                raise RuntimeError("Crash fixture did not write readiness file")
            if process.poll() is not None:
                raise RuntimeError("Crash fixture unexpectedly exited before kill")
            process.kill()
            process.wait(timeout=10)
            print("TOWER_NATIVE_CRASH_FORCED_TERMINATION")
        finally:
            if process.poll() is None:
                process.kill()
                process.wait(timeout=10)
    result = subprocess.run(cmd("crash-resume", resume), timeout=30)
    if result.returncode or not resume.exists() or "TOWER_PERSISTENCE_CRASH-RESUME_OK" not in resume.read_text(errors="replace"):
        raise RuntimeError("Forced termination recovery failed")
    print("TOWER_NATIVE_CRASH_RECOVERY_OK")
except Exception:
    for log in (seed, output, resume):
        if log.exists():
            print(f"--- {log.name} ---")
            print(log.read_text(errors="replace")[-12000:])
    raise
finally:
    ready.unlink(missing_ok=True)
