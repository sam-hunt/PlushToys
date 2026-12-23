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

# Nothing is exempt from cross-language parity. The two rulesStrings lists
# (the show-off log rules and the statue rule pack) may change count per
# language in the game, and the sidecar marks them fullListAllowed, but parity
# still holds every language to the longest translation of them. Exempt
# "rulesStrings" here if a language needs rules the others do not.
engine.PARITY_EXEMPT_FIELDS = set()

# RATIONALE: no DLC is a hard dependency (About.xml's modDependencies lists
# only Harmony). Biotech is soft but its gated root ships defs with text, so
# the sidecar must have been generated with it. Ideology, Anomaly and Odyssey
# have no compat root, so they ship no text and the sidecar does not need them.
engine.REQUIRED_DLCS = {"Biotech"}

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
