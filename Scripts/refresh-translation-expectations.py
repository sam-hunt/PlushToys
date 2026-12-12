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

# RATIONALE: Harmony is the only hard dependency; no DLC is required and
# nothing is MayRequire-gated, so the baseline list is Core alone beside it.
# Biotech, Ideology, Anomaly and Odyssey content is optional and will sit in
# gated compat roots; when one lands that adds translatable text, switch to
# the engine's WORLDS (one per gate configuration) instead of this single
# list. No family sibling rides along. See the engine's header for the
# membership rule, the lowercase-id warning, and the pinning rationale;
# order is load order, the probe last.
engine.CANONICAL_ACTIVE_MODS = [
    "brrainz.harmony",
    "ludeon.rimworld",
    "shunter.plushtoys",
    "shunter.l10nprobe",
]

raise SystemExit(engine.main())
