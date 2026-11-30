import org.jetbrains.intellij.platform.gradle.TestFrameworkType

plugins {
    id("java")
    id("org.jetbrains.intellij.platform") version "2.20.1"
    id("org.jetbrains.intellij.platform.grammarkit") version "2.20.1"
}

val useIdeaForTests = providers.gradleProperty("mond.test.idea")
        .map(String::toBoolean)
        .getOrElse(false)

group = "com.mondlang"
version = "1.0.0"

repositories {
    mavenCentral()
    intellijPlatform {
        defaultRepositories()
    }
}

dependencies {
    intellijPlatform {
        if (useIdeaForTests) {
            intellijIdea("2026.3")
        } else {
            rider("2026.3") {
                useInstaller = false
            }
        }
        testFramework(TestFrameworkType.Platform)
        bundledModule("intellij.spellchecker")
        grammarKit("2023.3.4")
        jflex("1.10.17")
    }
    testImplementation("junit:junit:4.13.2")
}

java {
    sourceCompatibility = JavaVersion.VERSION_21
    targetCompatibility = JavaVersion.VERSION_21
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
    compileJava {
        dependsOn(generateLexer, generateParser)
    }
    compileTestJava {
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

sourceSets {
    main {
        java {
            srcDir(tasks.generateLexer)
            srcDir(tasks.generateParser)
        }
    }
}

intellijPlatform {
    pluginConfiguration {
        id = "cool.nofish.mondlanguage"
        name = "Mond Language Support"
        version = project.version.toString()
        description = "Mond language support for Rider: syntax highlighting, parsing, completion, navigation and refactoring."
        vendor {
             name = "Mond Language Plugin"
        }
        ideaVersion {
            sinceBuild = "263"
        }
        changeNotes = """
            <ul>
              <li>Initial EAP release: Mond syntax parsing and PSI for .mnd and .mond files.</li>
              <li>Syntax highlighting, color settings, commenting and code completion.</li>
              <li>Annotator, references, find usages, rename, folding, structure view and symbol navigation.</li>
            </ul>
        """.trimIndent()
    }
    publishing {
        token = providers.gradleProperty("intellijPlatformPublishingToken")
        channels = listOf("eap")
    }
}
