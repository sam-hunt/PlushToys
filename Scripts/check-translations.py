#!/usr/bin/env python3
# Plush Toys' config shim over the shared translation-checker engine
# (l10n/checker/check_translations.py, the rimworld-l10n submodule). The engine
# holds all logic; this file holds only this repo's config and the rationale
# behind it.
# Usage from the repo root:
#   python3 Scripts/check-translations.py [--strict] [--root PATH]
# If l10n/ is empty, run: git submodule update --init

import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parent.parent / "l10n" / "checker"))
import check_translations as engine  # noqa: E402  (import after sys.path edit)

engine.REPO_ROOT = Path(__file__).resolve().parent.parent

# No [TranslationCanChangeCount]-style matching-token fields in this repo:
# it has no defs with text fields yet.
engine.PARITY_EXEMPT_FIELDS = set()

# RATIONALE: no DLC is a hard dependency (About.xml's modDependencies lists
# only Harmony). Biotech, Ideology, Anomaly and Odyssey content is optional
# and will live in gated compat roots under 1.7/Mods/<Name>/, so a baseline
# sidecar needs none of them. When a gated root's text lands, revisit this
# together with the refresh shim's CANONICAL_ACTIVE_MODS or WORLDS.
engine.REQUIRED_DLCS = set()

# No def subclasses rolled into a base-type database.
engine.DEF_TYPE_ALIASES = {}

# The Keyed surface is 1.7/Languages/English/Keyed/PlushToys.xml (keys
# prefixed PLT_).
engine.ALLOW_NO_KEYED_SURFACE = False

# The settings window's category key doubles as the Workshop title: each
# language's title line in .steamworkshop/Description/ must equal its value,
# so a rename lands in both.
engine.WORKSHOP_TITLE_KEY = "PLT_SettingsCategory"

raise SystemExit(engine.main())
