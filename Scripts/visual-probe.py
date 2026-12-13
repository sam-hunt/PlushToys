#!/usr/bin/env python3
# Dev-only visual probe: builds the mod with the screenshot driver compiled in
# (-p:VisualProbe=true, Source/1.7/Dev/VisualProbe.cs), boots the real game on a pinned mod
# list with -quicktest -pltprobe, lets the driver spawn the toy lineup and take PLT_probe_*.png
# screenshots, then restores the normal deploy and prints where the PNGs and the relevant log
# lines are. Opens the game fullscreen on the desktop for a couple of minutes; the game must
# be closed first.
#   python3 Scripts/visual-probe.py [--mods full|core] [--timeout SECONDS]
# The first boot spends about 3 minutes inside the Play scene load before any map exists.
# "core" skips the DLCs: no Biotech, so no child/baby/crib rows.
# Reuses the shared engine's boot helpers (l10n/refresh/refresh_expectations.py); the engine's
# rimworld_path() also demands the L10nProbe mod, which this script does not need, so the
# install is resolved here.

import argparse
import os
import re
import shutil
import subprocess
import sys
import tempfile
import time
from pathlib import Path

REPO = Path(__file__).resolve().parent.parent
sys.path.insert(0, str(REPO / "l10n" / "refresh"))
import refresh_expectations as engine  # noqa: E402  (import after sys.path edit)

MODS = {
    "full": [
        "brrainz.harmony",
        "ludeon.rimworld",
        "ludeon.rimworld.royalty",
        "ludeon.rimworld.ideology",
        "ludeon.rimworld.biotech",
        "ludeon.rimworld.anomaly",
        "ludeon.rimworld.odyssey",
        "shunter.plushtoys",
    ],
    "core": ["brrainz.harmony", "ludeon.rimworld", "shunter.plushtoys"],
}


def run(cmd, **kw):
    print("$ " + " ".join(str(c) for c in cmd))
    return subprocess.run(cmd, **kw)


def build(*extra):
    result = run(["dotnet", "build", *extra], cwd=REPO)
    if result.returncode != 0:
        sys.exit(f"build failed: {' '.join(extra)}")


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument("--mods", choices=sorted(MODS), default="full")
    ap.add_argument("--timeout", type=int, default=900)
    args = ap.parse_args()

    rw = os.environ.get("RIMWORLD_PATH")
    layout = engine.game_layout(rw) if rw else None
    if layout is None:
        sys.exit("RIMWORLD_PATH is unset or has no RimWorld.exe")
    rw = Path(rw)
    if engine.game_is_running():
        sys.exit("RimWorld is already running; close it first")

    data = engine.modsconfig_path().parent.parent
    shots = data / "Screenshots"
    log = data / layout.log_relpath
    for old in [*shots.glob("PLT_probe_*.png"), shots / "PLT_probe_trace.txt"]:
        old.unlink(missing_ok=True)

    out = Path(tempfile.mkdtemp(prefix="plt-probe-", dir=os.environ.get("TMPDIR", "/tmp")))
    started = time.time()
    try:
        build("Source/1.7/PlushToys.csproj", "-c", "Release", "-p:VisualProbe=true")
        with engine.pinned_boot(rw, MODS[args.mods]):
            print(f"Launching {layout.exe} -quicktest -pltprobe ({args.mods} mods)...")
            try:
                subprocess.run([f"./{layout.exe}", "-quicktest", "-pltprobe"], cwd=rw,
                               check=False, timeout=args.timeout)
            except subprocess.TimeoutExpired:
                print(f"TIMEOUT after {args.timeout}s: killing the game", file=sys.stderr)
                subprocess.run(["taskkill.exe", "/IM", layout.exe, "/F"], check=False)
    finally:
        # The Mods folder must never keep the probe build.
        build("PlushToys.sln", "-c", "Release")

    found = sorted(shots.glob("PLT_probe_*.png"))
    for png in found:
        shutil.copy2(png, out / png.name)
    print(f"\n{len(found)} screenshot(s) in {out}")
    for png in sorted(out.glob("*.png")):
        print("  " + str(png))

    trace = shots / "PLT_probe_trace.txt"
    if trace.is_file():
        print(f"\nProbe trace ({trace}):")
        print(trace.read_text(encoding="utf-8", errors="replace"))

    if log.is_file() and log.stat().st_mtime >= started:
        print(f"\nLog lines from {log}:")
        text = log.read_text(encoding="utf-8", errors="replace")
        for line in text.splitlines():
            if "[Plush Toys]" in line or re.search(r"\bERROR\b", line):
                print("  " + line)
    else:
        print(f"\nNo fresh log at {log}")


if __name__ == "__main__":
    main()
