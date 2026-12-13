#!/usr/bin/env python3
# Pre-release integration smoke test: boots the real game once with Plush
# Toys and its dependencies on a pinned minimal list where the baseline is
# a clean log, then classifies every logged error/warning by origin and
# fails on anything attributed to this mod or an integration seam. Thin
# shim over the shared engine in l10n/smoke/startup_smoke.py (see its header
# for mechanics and the BetterTradersGuild v1.1.0 CWTL incident this exists
# to catch).
#
# Run this before every release, with the game closed:
#   python3 Scripts/integration-smoke-test.py              # boot + scan
#   python3 Scripts/integration-smoke-test.py --no-launch  # rescan last log
#   python3 Scripts/integration-smoke-test.py --strict     # any error fails

import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent.parent / "l10n" / "smoke"))
import startup_smoke as engine  # noqa: E402

engine.REPO_ROOT = Path(__file__).resolve().parent.parent

engine.PACKAGE_ID = "shunter.plushtoys"

# RATIONALE: the l10n CANONICAL_ACTIVE_MODS (Harmony, Core; the refresh shim
# explains them) plus Biotech, so the gated 1.7/Mods/Biotech/ root loads and its
# defs, patch and C# seams run. Ideology, Anomaly and Odyssey are not
# integrated yet; add one here with its first compat root. Probe last
# (auto-quit).
engine.SMOKE_ACTIVE_MODS = [
    "brrainz.harmony",
    "ludeon.rimworld",
    "ludeon.rimworld.biotech",
    "shunter.plushtoys",
    "shunter.l10nprobe",
]

# Assembly/namespace name, the C# log prefix (also the About.xml display
# name, which the engine derives and appends itself), and the def prefix.
engine.OWN_PATTERNS = ["PlushToys", "[Plush Toys]", "PLT_"]

# No integration seams yet.
engine.INTEGRATION_PATTERNS = {}

raise SystemExit(engine.main())
