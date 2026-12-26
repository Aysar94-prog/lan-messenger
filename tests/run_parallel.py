"""Runs the two-engine Python suites side by side.

Each suite uses fixed loopback addresses, so every one gets its own 127.x.0.* network by rewriting
the address prefix in a temporary copy; the checks themselves are unchanged.

python tests/run_parallel.py <java.exe> <java classes> <CsharpHarness.dll> <output root> [suite ...]
"""
import concurrent.futures as pool, os, pathlib, re, shutil, subprocess, sys, time

SUITES = """voice_drafts voice_scheduler voice_drafts_android voice_scheduler_android voice_interop integration
features images upload_policy direct_downloads transfers android_ordinary_transfer android_resume
mixed_transfer_sources delete_conversation group_membership group_migration_broadcast ownership_transfer
offline_lifecycle""".split()
WORKERS, LIMIT = int(os.environ.get("LANMSG_TEST_WORKERS", "3")), 900

here = pathlib.Path(__file__).resolve().parent
java, classes, harness, out = sys.argv[1:5]
chosen = sys.argv[5:] or SUITES
out = pathlib.Path(out).resolve()

def run(item):
    number, name = item
    # Beside the originals' relative position, so that paths built from __file__ still resolve.
    home = out / "suites" / f"{number:02d}-{name}"
    copy = home / "tests"
    shutil.rmtree(home, ignore_errors=True)
    copy.mkdir(parents=True)
    for source in here.glob("*.py"):
        text = source.read_text(encoding="utf-8")
        (copy / source.name).write_text(re.sub(r"(?<![\d.])127\.0\.0\.", f"127.{number + 20}.0.", text), encoding="utf-8")
    started = time.time()
    with open(home / "log.txt", "w", encoding="utf-8") as log:
        try:
            code = subprocess.run([sys.executable, str(copy / f"{name}.py"), java, classes, harness, str(home)],
                                  stdout=log, stderr=subprocess.STDOUT, cwd=here.parent, timeout=LIMIT).returncode
        except subprocess.TimeoutExpired:
            code = "TIMEOUT"
    return name, code, time.time() - started, home / "log.txt"

failed = 0
with pool.ThreadPoolExecutor(WORKERS) as workers:
    for done in pool.as_completed([workers.submit(run, item) for item in enumerate(chosen)]):
        name, code, seconds, log = done.result()
        failed += code != 0
        print(f"{'PASS' if code == 0 else 'FAIL'} {name} {seconds:.0f}s", flush=True)
        if code != 0:
            print(f"  exit {code}, {log}\n  " + "\n  ".join(log.read_text(encoding="utf-8", errors="replace").splitlines()[-12:]), flush=True)
print(f"{len(chosen) - failed} passed, {failed} failed")
sys.exit(1 if failed else 0)
