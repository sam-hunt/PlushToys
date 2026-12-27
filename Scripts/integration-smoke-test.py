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

# RATIONALE: Harmony, Core and every DLC, the list the visual probe's "full"
# boot uses, so one boot reaches each DLC seam: the gated 1.7/Mods/Biotech/
# root with its defs, patch and C#, the DLC animals in the toy pool, and the
# relic and statue patches, whose vanilla targets run only with Ideology and
# Odyssey. This list is wider than the refresh shim's on purpose: the sidecar
# needs only the DLCs whose roots ship text. Probe last (auto-quit).
engine.SMOKE_ACTIVE_MODS = [
    "brrainz.harmony",
    "ludeon.rimworld",
    "ludeon.rimworld.royalty",
    "ludeon.rimworld.ideology",
    "ludeon.rimworld.biotech",
    "ludeon.rimworld.anomaly",
    "ludeon.rimworld.odyssey",
    "shunter.plushtoys",
    "shunter.l10nprobe",
]

# Assembly/namespace name, the C# log prefix and the def prefix. The game
# attributes def and patch errors to the About.xml display name ("Plush
# Toys!"), which the engine derives and appends itself.
engine.OWN_PATTERNS = ["PlushToys", "[Plush Toys]", "PLT_"]

# No integration mod is on the list above, so there is no seam to attribute
# to one. The supported mods (Combat Extended, the Vanilla Expanded Framework,
# Toddlers, Simple Baby Carry, The Sims Traits) are booted through the visual
# probe's --extra-mod instead.
engine.INTEGRATION_PATTERNS = {}

raise SystemExit(engine.main())
