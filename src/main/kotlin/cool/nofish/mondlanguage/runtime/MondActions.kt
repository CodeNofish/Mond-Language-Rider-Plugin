package cool.nofish.mondlanguage.runtime

import com.intellij.execution.ProgramRunnerUtil
import com.intellij.execution.RunManager
import com.intellij.execution.executors.DefaultRunExecutor
import com.intellij.openapi.actionSystem.AnAction
import com.intellij.openapi.actionSystem.AnActionEvent
import com.intellij.openapi.actionSystem.CommonDataKeys
import com.intellij.openapi.project.Project
import com.intellij.openapi.vfs.VirtualFile
import com.intellij.openapi.wm.ToolWindowManager
import cool.nofish.mondlanguage.MondFileType
import cool.nofish.mondlanguage.MondI18n

private fun mondFile(event: AnActionEvent): VirtualFile? {
    val file = event.getData(CommonDataKeys.PSI_FILE) ?: return null
    if (file.fileType != MondFileType.INSTANCE) return null
    return file.virtualFile
}

class MondRunScriptAction : AnAction() {
    override fun update(event: AnActionEvent) {
        event.presentation.text = MondI18n.message("action.run.script")
        event.presentation.isEnabledAndVisible = event.project != null && mondFile(event) != null
    }

    override fun actionPerformed(event: AnActionEvent) {
        val project = event.project ?: return
        val file = mondFile(event) ?: return
        val factory = MondRunConfigurationType.getInstance().configurationFactories.first()
        val runManager = RunManager.getInstance(project)
        val settings = runManager.createConfiguration("Mond: ${file.name}", factory)
        val configuration = settings.configuration as? MondRunConfiguration ?: return
        configuration.scriptPath = file.path
        val runtime = MondRuntimeSettings.getInstance(project)
        configuration.interpreterPath = runtime.getInterpreterPath()
        configuration.arguments = "%SCRIPT%"
        configuration.workingDirectory = file.parent?.path
        ProgramRunnerUtil.executeConfiguration(settings, DefaultRunExecutor.getRunExecutorInstance())
    }
}

class MondOpenReplHereAction : AnAction() {
    override fun update(event: AnActionEvent) {
        event.presentation.text = MondI18n.message("action.open.repl")
        event.presentation.isEnabledAndVisible = event.project != null && mondFile(event) != null
    }

    override fun actionPerformed(event: AnActionEvent) {
        val project = event.project ?: return
        val file = mondFile(event) ?: return
        openRepl(project, file.parent?.path)
    }

    companion object {
        @JvmStatic
        fun openRepl(project: Project, directory: String?) {
            val window = ToolWindowManager.getInstance(project).getToolWindow("Mond REPL") ?: return
            window.show {
                if (directory != null) MondReplManager.getInstance(project).setWorkingDirectory(directory)
            }
        }
    }
}
