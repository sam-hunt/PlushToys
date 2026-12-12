# Glossary, Plush Toys-specific terminology

Per-language files here (`German.md`, `Russian.md`, `ChineseSimplified.md`,
and so on, named after the RimWorld language folder) hold everything about
a language's translation that is specific to this mod: how "plush toy" and
any settings vocabulary are rendered, which vanilla terms they were grounded
against, and any terms pending native review.

None exist yet: translation passes are deferred until shortly before the
first release.

Family-shared, mod-independent findings, LanguageWorker mechanics, style
and corpus rules, and vanilla-grounded common vocabulary, live upstream in
the `l10n/` submodule at `l10n/languages/<Language>.md` (canonical checkout:
`~/dev/rimworld-l10n`), since they apply to any mod in the family, not just
this one.

When a future translation pass coins a new Plush Toys-specific term, record
it here. If a pass instead surfaces a correction to shared mechanics or
vocabulary, send that fix upstream to the l10n repo rather than duplicating
it here.
