import org.jetbrains.intellij.platform.gradle.IntelliJPlatformType
import org.jetbrains.intellij.platform.gradle.TestFrameworkType

plugins {
    id("org.jetbrains.kotlin.jvm")
    id("org.jetbrains.changelog")
    id("org.jetbrains.qodana")
    id("org.jetbrains.intellij.platform")
    id("org.jetbrains.intellij.platform.grammarkit")
}

// Target IDE is selected through Gradle properties (see gradle.properties and README.md).
val platformType = providers.gradleProperty("platformType").get()
val platformVersion = providers.gradleProperty("platformVersion").get()
val localIdeaPath = providers.gradleProperty("mond.localIdeaPath")

dependencies {
    testImplementation(libs.junit)

    // IntelliJ Platform Gradle Plugin Dependencies Extension:
    // https://plugins.jetbrains.com/docs/intellij/tools-intellij-platform-gradle-plugin-dependencies-extension.html
    intellijPlatform {
        when (platformType) {
            "AI" -> androidStudio(platformVersion)
            "CL" -> clion(platformVersion)
            "DB", "DG" -> datagrip(platformVersion)
            "DS" -> dataspell(platformVersion)
            "FB", "FLIJ" -> fleetBackend(platformVersion)
            "GW" -> gateway(platformVersion)
            "GO" -> goland(platformVersion)
            "IC", "IJ", "IU" -> {
                if (localIdeaPath.isPresent) local(localIdeaPath.get())
                else intellijIdea(platformVersion)
            }
            "MPS" -> mps(platformVersion)
            "PS" -> phpstorm(platformVersion)
            "PC", "PY" -> pycharm(platformVersion)
            "RD" -> rider(platformVersion)
            "RM" -> rubymine(platformVersion)
            "RR" -> rustRover(platformVersion)
            "WS" -> webstorm(platformVersion)
            "JC", "JBC" -> create(IntelliJPlatformType.JetBrainsClient, platformVersion)
            else -> error("Unsupported platformType '$platformType'. See README.md for supported codes.")
        }
        testFramework(TestFrameworkType.Platform)
        bundledModule("intellij.spellchecker")
        grammarKit("2023.3.4")
        jflex("1.10.17")
    }
}

// IntelliJ Platform 2026.3 ships Java 25 bytecode; compile and test with JDK 25.
kotlin {
    jvmToolchain(25)
}

sourceSets {
    main {
        java {
            srcDir(tasks.generateLexer)
            srcDir(tasks.generateParser)
        }
    }
}

tasks {
    generateLexer {
        sourceFile = file("src/main/grammar/Mond.flex")
        javaLauncher = project.javaToolchains.launcherFor {
            languageVersion = JavaLanguageVersion.of(25)
        }
    }
    generateParser {
        sourceFile = file("src/main/grammar/Mond.bnf")
        javaLauncher = project.javaToolchains.launcherFor {
            languageVersion = JavaLanguageVersion.of(25)
        }
    }
    // Kotlin and generated Java are compiled jointly; generated sources must exist first.
    compileKotlin {
        dependsOn(generateLexer, generateParser)
    }
    compileTestKotlin {
        dependsOn(generateLexer, generateParser)
    }
    withType<JavaCompile> {
        options.encoding = "UTF-8"
        options.compilerArgs.add("-Xlint:deprecation")
    }
    withType<Test> {
        useJUnit()
    }
    named("buildSearchableOptions") {
        if (this is JavaExec) {
            javaLauncher = project.javaToolchains.launcherFor {
                languageVersion = JavaLanguageVersion.of(25)
            }
        }
    }
}

intellijPlatform {
    pluginConfiguration {
        id = "cool.nofish.mondlanguage"
        name = "Mond Language Support"
        version = project.version.toString()
        description = "Mond language support for JetBrains IDEs: syntax highlighting, parsing, completion, navigation and refactoring for .mnd and .mond files."
        vendor {
            name = "Mond Language Plugin"
        }
        ideaVersion {
            sinceBuild = "263"
        }
        changeNotes = """
            <ul>
              <li>Reimplemented the plugin in Kotlin.</li>
              <li>Added multi-IDE build, test and verification in CI.</li>
              <li>Mond syntax parsing and PSI for .mnd and .mond files.</li>
              <li>Syntax highlighting, color settings, commenting and code completion.</li>
              <li>Annotator, references, find usages, rename, folding, structure view and symbol navigation.</li>
              <li>Configurable analysis limits and English/Chinese UI localization.</li>
              <li>Mond run configuration, REPL, remote debugger and Unity integration.</li>
            </ul>
        """.trimIndent()
    }
    publishing {
        token = providers.environmentVariable("JETBRAINS_MARKETPLACE_TOKEN")
            .orElse(providers.gradleProperty("intellijPlatformPublishingToken"))
        channels = listOf("default")
    }
    pluginVerification {
        ides {
            current()
            create(IntelliJPlatformType.IntellijIdeaUltimate, platformVersion)
            create(IntelliJPlatformType.PyCharm, "2026.3.0.2")
            create(IntelliJPlatformType.GoLand, "2026.3.0.1")
            create(IntelliJPlatformType.Rider, platformVersion) {
                useInstaller = false
            }
            create(IntelliJPlatformType.WebStorm, "2026.2.5.1")
            create(IntelliJPlatformType.CLion, "2026.2.5.1")
            create(IntelliJPlatformType.PhpStorm, "2026.2.5.1")
            create(IntelliJPlatformType.RubyMine, "2026.2.5.1")
            create(IntelliJPlatformType.RustRover, "2026.3.1.1")
            create(IntelliJPlatformType.DataGrip, "2026.3.0.1")
        }
    }
}
