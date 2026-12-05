package cool.nofish.mondlanguage.runtime

import com.intellij.execution.configurations.ConfigurationFactory
import com.intellij.execution.configurations.ConfigurationType
import com.intellij.execution.configurations.ConfigurationTypeBase
import com.intellij.execution.configurations.ConfigurationTypeUtil
import com.intellij.execution.configurations.GeneralCommandLine
import com.intellij.execution.configurations.LocatableConfigurationBase
import com.intellij.execution.configurations.LocatableRunConfigurationOptions
import com.intellij.execution.configurations.RunConfiguration
import com.intellij.execution.configurations.RunProfileState
import com.intellij.execution.configurations.RuntimeConfigurationException
import com.intellij.execution.process.OSProcessHandler
import com.intellij.execution.runners.ExecutionEnvironment
import com.intellij.openapi.options.SettingsEditor
import com.intellij.openapi.project.Project
import com.intellij.ui.components.JBTextField
import com.intellij.util.ui.FormBuilder
import cool.nofish.mondlanguage.MondI18n
import cool.nofish.mondlanguage.MondIcons
import javax.swing.JPanel

class MondRunConfigurationType : ConfigurationTypeBase(
    ID,
    "Mond Script",
    "Run a Mond script with an interpreter, dotnet or Unity",
    MondIcons.FILE
) {
    init {
        addFactory(Factory(this))
    }

    companion object {
        const val ID = "MondRunConfiguration"

        @JvmStatic
        fun getInstance(): MondRunConfigurationType =
            ConfigurationTypeUtil.findConfigurationType(MondRunConfigurationType::class.java)
    }

    class Factory(type: ConfigurationType) : ConfigurationFactory(type) {
        override fun getId(): String = "MondScript"

        override fun createTemplateConfiguration(project: Project): RunConfiguration =
            MondRunConfiguration(project, this, "Mond Script")
    }
}

class MondRunOptions : LocatableRunConfigurationOptions() {
    @JvmField
    var scriptPath: String = ""

    @JvmField
    var interpreterPath: String = ""

    @JvmField
    var arguments: String = "%SCRIPT%"

    @JvmField
    var workingDirectoryPath: String = ""
}

class MondRunConfiguration(
    project: Project,
    factory: ConfigurationFactory,
    name: String?
) : LocatableConfigurationBase<MondRunOptions>(project, factory, name) {

    override fun getDefaultOptionsClass(): Class<out LocatableRunConfigurationOptions> = MondRunOptions::class.java

    override fun getOptions(): MondRunOptions = super.getOptions() as MondRunOptions

    var scriptPath: String
        get() = options.scriptPath
        set(value) {
            options.scriptPath = value
        }

    var interpreterPath: String
        get() = options.interpreterPath
        set(value) {
            options.interpreterPath = value
        }

    var arguments: String
        get() = options.arguments
        set(value) {
            options.arguments = value
        }

    var workingDirectory: String?
        get() = options.workingDirectoryPath.ifEmpty { null }
        set(value) {
            options.workingDirectoryPath = value ?: ""
        }

    override fun getConfigurationEditor(): SettingsEditor<out RunConfiguration> = MondRunSettingsEditor()

    override fun checkConfiguration() {
        if (scriptPath.isBlank()) {
            throw RuntimeConfigurationException(MondI18n.message("run.error.script"))
        }
        if (interpreterPath.isBlank()) {
            throw RuntimeConfigurationException(MondI18n.message("run.error.interpreter"))
        }
    }

    override fun getState(
        executor: com.intellij.execution.Executor,
        environment: ExecutionEnvironment
    ): RunProfileState = object : com.intellij.execution.configurations.CommandLineState(environment) {
        override fun startProcess(): OSProcessHandler {
            val expanded = arguments.replace("%SCRIPT%", scriptPath)
            val commandLine = GeneralCommandLine(interpreterPath)
            expanded.split(Regex("\\s+")).filter { it.isNotEmpty() }.forEach { commandLine.addParameter(it) }
            workingDirectory?.let { commandLine.workDirectory = java.io.File(it) }
            return OSProcessHandler(commandLine)
        }
    }
}

class MondRunSettingsEditor : SettingsEditor<MondRunConfiguration>() {
    private val script = JBTextField()
    private val interpreter = JBTextField()
    private val arguments = JBTextField()

    override fun createEditor(): JPanel = FormBuilder.createFormBuilder()
        .addLabeledComponent(MondI18n.message("run.script"), script)
        .addLabeledComponent(MondI18n.message("run.interpreter"), interpreter)
        .addLabeledComponent(MondI18n.message("run.arguments"), arguments)
        .panel

    override fun resetEditorFrom(configuration: MondRunConfiguration) {
        script.text = configuration.scriptPath
        interpreter.text = configuration.interpreterPath
        arguments.text = configuration.arguments
    }

    override fun applyEditorTo(configuration: MondRunConfiguration) {
        configuration.scriptPath = script.text.trim()
        configuration.interpreterPath = interpreter.text.trim()
        configuration.arguments = arguments.text.trim().ifEmpty { "%SCRIPT%" }
    }
}
