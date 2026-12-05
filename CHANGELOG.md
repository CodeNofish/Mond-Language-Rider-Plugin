<!-- Keep a Changelog guide -> https://keepachangelog.com -->

# Mond Language Support Changelog

## [Unreleased]

## [1.0.1]
### Added
- Configurable member inference depth, module directory depth, project scan and import candidate limits.
- English/Chinese localization with a system-language-following mode.
- Mond run configuration, interactive REPL tool window and remote debugger (port 1597) with `debugger;` markers.
- C# host binding navigation and Unity `Assets` project/module integration.
- Multi-IDE CI verification, Qodana inspection and Dependabot updates.

### Changed
- Reimplemented the plugin in Kotlin and aligned the build with JDK 25 and Gradle 9.9.2.

## [1.0.0]
### Added
- Initial EAP release: Mond lexer, parser and PSI for `.mnd` and `.mond` files.
- Syntax highlighting, color settings, commenting and code completion.
- Annotator, references, find usages, rename, folding, structure view and symbol navigation.
- Kotlin implementation and multi-IDE CI verification.
