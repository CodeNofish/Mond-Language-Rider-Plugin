package cool.nofish.mondlanguage

import com.intellij.openapi.options.SearchableConfigurable
import com.intellij.openapi.project.Project
import cool.nofish.mondlanguage.runtime.MondRuntimeSettings
import org.jetbrains.annotations.Nls
import org.jetbrains.annotations.NotNull
import javax.swing.BoxLayout
import javax.swing.JCheckBox
import javax.swing.JComboBox
import javax.swing.JComponent
import javax.swing.JLabel
import javax.swing.JPanel
import javax.swing.JScrollPane
import javax.swing.JSpinner
import javax.swing.JTextArea
import javax.swing.JTextField
import javax.swing.SpinnerNumberModel

class MondProjectSettingsConfigurable(@NotNull project: Project) : SearchableConfigurable {
    private val settings = MondProjectSettings.getInstance(project)
    private val appSettings = MondAppSettings.getInstance()
    private val runtime = MondRuntimeSettings.getInstance(project)
    private var panel: JPanel? = null
    private var searchDirectories: JTextArea? = null
    private var providedGlobals: JTextArea? = null
    private var searchBesideScript: JCheckBox? = null
    private var useImplicitGlobals: JCheckBox? = null
    private var makeRootDeclarationsGlobal: JCheckBox? = null
    private var autoImportEnabled: JCheckBox? = null
    private var language: JComboBox<String>? = null
    private var memberInferenceDepth: JSpinner? = null
    private var moduleSearchDepth: JSpinner? = null
    private var projectScanFileLimit: JSpinner? = null
    private var importCandidateLimit: JSpinner? = null
    private var interpreterPath: JTextField? = null
    private var replArguments: JTextField? = null
    private var unityExecutable: JTextField? = null
    private var debuggerPort: JSpinner? = null
    private var unityIntegration: JCheckBox? = null

    @NotNull
    override fun getId(): String = "mond.project.settings"

    @Nls
    override fun getDisplayName(): String = MondI18n.message("settings.display.name")

    override fun createComponent(): JComponent? {
        panel?.let { return it }
        val root = JPanel()
        root.layout = BoxLayout(root, BoxLayout.Y_AXIS)

        root.add(JLabel(MondI18n.message("settings.language")))
        val languageBox = JComboBox(languageLabels())
        root.add(languageBox)

        root.add(JLabel(MondI18n.message("settings.search.directories")))
        val dirs = JTextArea(4, 40)
        root.add(JScrollPane(dirs))

        root.add(JLabel(MondI18n.message("settings.provided.globals")))
        val globals = JTextArea(4, 40)
        root.add(JScrollPane(globals))

        val beside = JCheckBox(MondI18n.message("settings.search.beside"))
        val implicit = JCheckBox(MondI18n.message("settings.implicit.globals"))
        val rootGlobal = JCheckBox(MondI18n.message("settings.root.globals"))
        val autoImport = JCheckBox(MondI18n.message("settings.auto.import"))
        root.add(beside)
        root.add(implicit)
        root.add(rootGlobal)
        root.add(autoImport)

        root.add(JLabel(MondI18n.message("settings.limits")))
        val depth = JSpinner(SpinnerNumberModel(40, 1, 200, 1))
        root.add(JLabel(MondI18n.message("settings.member.depth")))
        root.add(depth)
        val moduleDepth = JSpinner(SpinnerNumberModel(40, 1, 200, 1))
        root.add(JLabel(MondI18n.message("settings.module.depth")))
        root.add(moduleDepth)
        val scanFiles = JSpinner(SpinnerNumberModel(5000, 100, 100_000, 100))
        root.add(JLabel(MondI18n.message("settings.scan.files")))
        root.add(scanFiles)
        val candidates = JSpinner(SpinnerNumberModel(200, 1, 5000, 10))
        root.add(JLabel(MondI18n.message("settings.candidates")))
        root.add(candidates)

        root.add(JLabel(MondI18n.message("settings.runtime")))
        val interpreter = JTextField(40)
        root.add(JLabel(MondI18n.message("settings.interpreter")))
        root.add(interpreter)
        val replArgs = JTextField(40)
        root.add(JLabel(MondI18n.message("settings.repl.arguments")))
        root.add(replArgs)
        val unityExe = JTextField(40)
        root.add(JLabel(MondI18n.message("settings.unity.executable")))
        root.add(unityExe)
        val port = JSpinner(SpinnerNumberModel(1597, 1, 65535, 1))
        root.add(JLabel(MondI18n.message("settings.debugger.port")))
        root.add(port)
        val unity = JCheckBox(MondI18n.message("settings.unity.integration"))
        root.add(unity)

        panel = root
        searchDirectories = dirs
        providedGlobals = globals
        searchBesideScript = beside
        useImplicitGlobals = implicit
        makeRootDeclarationsGlobal = rootGlobal
        autoImportEnabled = autoImport
        language = languageBox
        memberInferenceDepth = depth
        moduleSearchDepth = moduleDepth
        projectScanFileLimit = scanFiles
        importCandidateLimit = candidates
        interpreterPath = interpreter
        replArguments = replArgs
        unityExecutable = unityExe
        debuggerPort = port
        unityIntegration = unity

        reset()
        return root
    }

    override fun isModified(): Boolean {
        val dirs = searchDirectories ?: return false
        val globals = providedGlobals ?: return false
        val beside = searchBesideScript ?: return false
        val implicit = useImplicitGlobals ?: return false
        val rootGlobal = makeRootDeclarationsGlobal ?: return false
        val autoImport = autoImportEnabled ?: return false
        val languageBox = language ?: return false
        val depth = memberInferenceDepth ?: return false
        val moduleDepth = moduleSearchDepth ?: return false
        val scanFiles = projectScanFileLimit ?: return false
        val candidates = importCandidateLimit ?: return false
        val interpreter = interpreterPath ?: return false
        val replArgs = replArguments ?: return false
        val unityExe = unityExecutable ?: return false
        val port = debuggerPort ?: return false
        val unity = unityIntegration ?: return false
        return !sameLines(dirs.text, settings.getSearchDirectories())
            || !sameLines(globals.text, settings.getProvidedGlobals())
            || beside.isSelected != settings.isSearchBesideScript()
            || implicit.isSelected != settings.isUseImplicitGlobals()
            || rootGlobal.isSelected != settings.isMakeRootDeclarationsGlobal()
            || autoImport.isSelected != settings.isAutoImportEnabled()
            || languageBox.selectedIndex != appSettings.getLanguageMode().ordinal
            || intValue(depth) != settings.getMemberInferenceDepth()
            || intValue(moduleDepth) != settings.getModuleSearchDepth()
            || intValue(scanFiles) != settings.getProjectScanFileLimit()
            || intValue(candidates) != settings.getImportCandidateLimit()
            || interpreter.text.trim() != runtime.getInterpreterPath()
            || replArgs.text.trim() != runtime.getReplArguments()
            || unityExe.text.trim() != runtime.getUnityExecutablePath()
            || intValue(port) != runtime.getDebuggerPort()
            || unity.isSelected != runtime.isUnityIntegrationEnabled()
    }

    override fun apply() {
        val dirs = searchDirectories ?: return
        val globals = providedGlobals ?: return
        val beside = searchBesideScript ?: return
        val implicit = useImplicitGlobals ?: return
        val rootGlobal = makeRootDeclarationsGlobal ?: return
        val autoImport = autoImportEnabled ?: return
        val languageBox = language ?: return
        val depth = memberInferenceDepth ?: return
        val moduleDepth = moduleSearchDepth ?: return
        val scanFiles = projectScanFileLimit ?: return
        val candidates = importCandidateLimit ?: return
        val interpreter = interpreterPath ?: return
        val replArgs = replArguments ?: return
        val unityExe = unityExecutable ?: return
        val port = debuggerPort ?: return
        val unity = unityIntegration ?: return
        settings.setSearchDirectories(lines(dirs.text))
        settings.setProvidedGlobals(lines(globals.text))
        settings.setSearchBesideScript(beside.isSelected)
        settings.setUseImplicitGlobals(implicit.isSelected)
        settings.setMakeRootDeclarationsGlobal(rootGlobal.isSelected)
        settings.setAutoImportEnabled(autoImport.isSelected)
        settings.setMemberInferenceDepth(intValue(depth))
        settings.setModuleSearchDepth(intValue(moduleDepth))
        settings.setProjectScanFileLimit(intValue(scanFiles))
        settings.setImportCandidateLimit(intValue(candidates))
        appSettings.setLanguageMode(modeAt(languageBox.selectedIndex))
        runtime.setInterpreterPath(interpreter.text)
        runtime.setReplArguments(replArgs.text)
        runtime.setUnityExecutablePath(unityExe.text)
        runtime.setDebuggerPort(intValue(port))
        runtime.setUnityIntegrationEnabled(unity.isSelected)
    }

    override fun reset() {
        val dirs = searchDirectories ?: return
        val globals = providedGlobals ?: return
        val beside = searchBesideScript ?: return
        val implicit = useImplicitGlobals ?: return
        val rootGlobal = makeRootDeclarationsGlobal ?: return
        val autoImport = autoImportEnabled ?: return
        val languageBox = language ?: return
        val depth = memberInferenceDepth ?: return
        val moduleDepth = moduleSearchDepth ?: return
        val scanFiles = projectScanFileLimit ?: return
        val candidates = importCandidateLimit ?: return
        val interpreter = interpreterPath ?: return
        val replArgs = replArguments ?: return
        val unityExe = unityExecutable ?: return
        val port = debuggerPort ?: return
        val unity = unityIntegration ?: return
        dirs.text = join(settings.getSearchDirectories())
        globals.text = join(settings.getProvidedGlobals())
        beside.isSelected = settings.isSearchBesideScript()
        implicit.isSelected = settings.isUseImplicitGlobals()
        rootGlobal.isSelected = settings.isMakeRootDeclarationsGlobal()
        autoImport.isSelected = settings.isAutoImportEnabled()
        languageBox.selectedIndex = appSettings.getLanguageMode().ordinal
        depth.value = settings.getMemberInferenceDepth()
        moduleDepth.value = settings.getModuleSearchDepth()
        scanFiles.value = settings.getProjectScanFileLimit()
        candidates.value = settings.getImportCandidateLimit()
        interpreter.text = runtime.getInterpreterPath()
        replArgs.text = runtime.getReplArguments()
        unityExe.text = runtime.getUnityExecutablePath()
        port.value = runtime.getDebuggerPort()
        unity.isSelected = runtime.isUnityIntegrationEnabled()
    }

    fun disposeUIComponent() {
        panel = null
        searchDirectories = null
        providedGlobals = null
        searchBesideScript = null
        useImplicitGlobals = null
        makeRootDeclarationsGlobal = null
        autoImportEnabled = null
        language = null
        memberInferenceDepth = null
        moduleSearchDepth = null
        projectScanFileLimit = null
        importCandidateLimit = null
        interpreterPath = null
        replArguments = null
        unityExecutable = null
        debuggerPort = null
        unityIntegration = null
    }

    companion object {
        private fun languageLabels(): Array<String> = arrayOf(
            MondI18n.message("settings.language.auto"),
            MondI18n.message("settings.language.english"),
            MondI18n.message("settings.language.chinese")
        )

        private fun modeAt(index: Int): MondAppSettings.LanguageMode =
            MondAppSettings.LanguageMode.entries.getOrElse(index) { MondAppSettings.LanguageMode.ENGLISH }

        private fun intValue(spinner: JSpinner): Int = (spinner.value as Number).toInt()

        private fun lines(text: String): List<String> =
            text.split(Regex("\\R")).map { it.trim() }.filter { it.isNotEmpty() }

        private fun join(lines: List<String>): String = lines.joinToString("\n")

        private fun sameLines(text: String, expected: List<String>): Boolean = lines(text) == expected
    }
}
