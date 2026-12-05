# Mond Language Support

IntelliJ Platform plugin for the Mond language (`.mnd` / `.mond`). The plugin is implemented in **Kotlin**; the lexer and parser are generated from `Mond.flex` / `Mond.bnf` by JFlex and Grammar-Kit at build time.

Features: syntax highlighting, color settings, commenting, context-aware completion and auto-import, annotations, reference resolution, find usages, rename, folding, structure view, documentation, inlay hints, intentions, live/postfix templates and spell checking.

## Target IDE

The target IDE is selected through Gradle properties in `gradle.properties`:

| platformType | Product |
| --- | --- |
| `IC`, `IJ`, `IU` | IntelliJ IDEA Community / Ultimate (default: `IC`) |
| `RD` | Rider |
| `PY`, `PC` | PyCharm |
| `GO` | GoLand |
| `WS` | WebStorm |
| `CL` | CLion |
| `PS` | PhpStorm |
| `RM` | RubyMine |
| `RR` | RustRover |
| `DB`, `DG` | DataGrip |
| `DS` | DataSpell |
| `AI` | Android Studio |
| `MPS`, `GW`, `FB`, `FLIJ`, `JC`, `JBC` | Other JetBrains products |

Override on the command line when needed:

```bash
./gradlew runIde -PplatformType=IC -PplatformVersion=2026.3
./gradlew check -PplatformType=RD -PplatformVersion=2026.3.0.2
```

Some products use independent version trains, so `platformVersion` must be overridden accordingly. Fixture tests are executed against IntelliJ IDEA (`IC`); the IDE matrix compiles the plugin against each product. JDK 25 is required.

## Development

```bash
./gradlew generateLexer generateParser   # regenerate lexer/parser (JDK 25 toolchain)
./gradlew check                          # compile and run Kotlin tests
./gradlew buildPlugin                    # build the plugin ZIP
./gradlew verifyPlugin                   # run IntelliJ Plugin Verifier
./gradlew runIde                         # launch the target IDE with the plugin
```

Run configurations for Rider, PyCharm, GoLand, tests and verification are provided under `.run/`.

## CI/CD

- **Build** (`build.yml`): builds the ZIP, runs tests, runs Plugin Verifier and checks against a matrix of 10 IDE families (IDEA, PyCharm, GoLand, Rider, WebStorm, CLion, PhpStorm, RubyMine, RustRover, DataGrip).
- **Code Inspection** (`code-inspection.yml`): Qodana analysis with the Plugin DevKit inspection profile.
- **Release EAP** (`release.yml`): on a `v*` tag, patches the changelog, verifies the plugin and publishes to the Marketplace `eap` channel.
- **Dependabot**: weekly Gradle and GitHub Actions dependency updates.

Publishing requires the `PUBLISH_TOKEN` repository secret (plus signing secrets if configured).
