#!/usr/bin/env python3
# Dev-only visual probe: builds the mod with the screenshot driver compiled in
# (-p:VisualProbe=true, Source/1.7/Dev/VisualProbe.cs), boots the real game on a pinned mod
# list with -quicktest -pltprobe, lets the driver spawn the toy lineup and take PLT_probe_*.png
# screenshots, then restores the normal deploy and prints where the PNGs and the relevant log
# lines are. Opens the game fullscreen on the desktop for a couple of minutes; the game must
# be closed first.
#   python3 Scripts/visual-probe.py [--mods full|core] [--extra-mod PACKAGEID]...
#                                   [--timeout SECONDS] [--dump-textures]
#                                   [--shader-cost]
# Screenshots and the trace (trace.txt) go to ProbeShots/<YYYY-MM-DD_HHMMSS>/ under the repo
# root (gitignored); the 10 newest run folders are kept. --dump-textures also passes
# -pltdumptex, so the driver writes the size ladder's source textures as PLT_probe_tex_*.png;
# those are game art and go to a fresh temp folder outside the repo, never into ProbeShots/.
# --shader-cost passes -pltshadercost, so the driver ends by timing the toy shaders
# (Source/1.7/Dev/Probe_ShaderCost.cs).
# The first boot spends about 3 minutes inside the Play scene load before any map exists.
# "core" skips the DLCs: no Biotech, so no child/baby/crib rows. --extra-mod loads another
# installed mod just before this one, for a compatibility run; a Workshop mod boots on the
# player's own settings for it, since the engine sets aside only the settings of local mods.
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
from datetime import datetime
from pathlib import Path

REPO = Path(__file__).resolve().parent.parent
SHOTS_ROOT = REPO / "ProbeShots"
KEEP_RUNS = 10
RUN_FOLDER = re.compile(r"^\d{4}-\d{2}-\d{2}_\d{6}$")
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
    ap.add_argument("--extra-mod", action="append", default=[], metavar="PACKAGEID",
                    help="an installed mod to load before this one, for a compatibility run "
                         "(repeatable)")
    ap.add_argument("--timeout", type=int, default=900)
    ap.add_argument("--dump-textures", action="store_true",
                    help="also write the size ladder's source textures (game art) to a temp folder")
    ap.add_argument("--shader-cost", action="store_true",
                    help="also time the toy shaders against the vanilla ones (frame cap lifted)")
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

    out = SHOTS_ROOT / datetime.now().strftime("%Y-%m-%d_%H%M%S")
    out.mkdir(parents=True, exist_ok=True)
    started = time.time()
    try:
        build("Source/1.7/PlushToys.csproj", "-c", "Release", "-p:VisualProbe=true")
        mods = MODS[args.mods]
        mods = [*mods[:-1], *(m.lower() for m in args.extra_mod), mods[-1]]
        with engine.pinned_boot(rw, mods):
            game_args = ["-quicktest", "-pltprobe"]
            if args.dump_textures:
                game_args.append("-pltdumptex")
            if args.shader_cost:
                game_args.append("-pltshadercost")
            print(f"Launching {layout.exe} {' '.join(game_args)} ({args.mods} mods"
                  + "".join(f", {m}" for m in args.extra_mod) + ")...")
            try:
                subprocess.run([f"./{layout.exe}", *game_args], cwd=rw,
                               check=False, timeout=args.timeout)
            except subprocess.TimeoutExpired:
                print(f"TIMEOUT after {args.timeout}s: killing the game", file=sys.stderr)
                subprocess.run(["taskkill.exe", "/IM", layout.exe, "/F"], check=False)
    finally:
        # The Mods folder must never keep the probe build.
        build("PlushToys.sln", "-c", "Release")

    textures = sorted(shots.glob("PLT_probe_tex_*.png"))
    found = [png for png in sorted(shots.glob("PLT_probe_*.png")) if png not in textures]
    for png in found:
        shutil.copy2(png, out / png.name)
    print(f"\n{len(found)} screenshot(s) in {out}")
    for png in sorted(out.glob("*.png")):
        print("  " + str(png))

    if textures:
        tex_dir = Path(tempfile.mkdtemp(prefix="plt-probe-tex-"))
        for png in textures:
            shutil.copy2(png, tex_dir / png.name)
            png.unlink()
        print(f"\n{len(textures)} texture dump(s) in {tex_dir}")

    trace = shots / "PLT_probe_trace.txt"
    if trace.is_file():
        shutil.copy2(trace, out / "trace.txt")
        print(f"\nProbe trace ({trace}):")
        print(trace.read_text(encoding="utf-8", errors="replace"))

    runs = sorted(d for d in SHOTS_ROOT.iterdir() if d.is_dir() and RUN_FOLDER.match(d.name))
    for old in runs[:-KEEP_RUNS]:
        shutil.rmtree(old)
    print(f"\nScreenshots: {out}")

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
