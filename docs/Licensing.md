# Licensing and distribution

BlunderKind's initial intent is open source. The project license is pending the owner's selection after engine packaging is evaluated. Make the selected license explicit in a root `LICENSE` before public distribution.

## Engine

Stockfish is GPL v3. Before distributing a Stockfish build, record its exact source revision, any changes, network weights, build recipe and artifact hashes. Include the applicable license and notices and provide access to the corresponding source for the shipped binary in a manner allowed by the license. Review Windows process separation and the complete Android packaging or linking design independently. Carry the same review into any future iOS distribution. [Stockfish upstream licensing terms](https://github.com/official-stockfish/Stockfish#terms-of-use)

## Libraries, data and artwork

- Create a release inventory of direct and transitive dependencies and native binaries, with versions, upstream URLs, terms and notices. Verify the exact package and native payload at release time.
- Record source, author, license, attribution and redistribution or modification conditions for opening data, puzzles, lessons, games, engine weights and optional offline content packs. Apply the same checks to bundled and downloadable packs.
- Keep artwork, fonts, sounds, branding and opponent text original or properly licensed. Record provenance and distribution rights rather than relying on availability online. Obtain permission before using real people as identifiable characters where needed.
- Ship required notices with each release and keep corresponding source and attribution records discoverable from distributed artifacts.
