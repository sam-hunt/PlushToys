#!/usr/bin/env python3
# Plush Toys' config shim over the shared sidecar-refresh engine
# (l10n/refresh/refresh_expectations.py, the rimworld-l10n submodule),
# which drives the L10nProbe dev mod (source at l10n/probe/; build/deploy it
# only from the canonical ~/dev/rimworld-l10n checkout). The engine holds all
# logic; this file holds only this repo's config and the rationale behind it.
# Usage is unchanged (game must be closed):
#   python3 Scripts/refresh-translation-expectations.py [--no-launch]
# If l10n/ is empty, run: git submodule update --init

import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent.parent / "l10n" / "refresh"))
import refresh_expectations as engine  # noqa: E402  (import after sys.path edit)

engine.REPO_ROOT = Path(__file__).resolve().parent.parent

engine.PACKAGE_ID = "shunter.plushtoys"

# RATIONALE: Harmony is the only hard dependency. Biotech is soft: its learning
# and baby play defs and their DefInjected live in the gated compat root
# 1.7/Mods/Biotech/, which only ADDS defs and adds no translatable field to a
# main-tree def, so one list with Biotech pinned covers every key (the engine's
# membership rule), and the checker demands those keys' translations from that
# root. If a gated root ever patches a [MustTranslate] field onto a main-tree
# def, switch to the engine's WORLDS. Ideology, Anomaly and Odyssey have no
# compat root, so they add no key; pin one here, and in the checker shim, with
# its first root that ships text. No family sibling rides along. See the engine's header for the
# lowercase-id warning and the pinning rationale; order is load order, the
# probe last.
engine.CANONICAL_ACTIVE_MODS = [
    "brrainz.harmony",
    "ludeon.rimworld",
    "ludeon.rimworld.biotech",
    "shunter.plushtoys",
    "shunter.l10nprobe",
]

raise SystemExit(engine.main())
