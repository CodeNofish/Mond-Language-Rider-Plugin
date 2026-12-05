package cool.nofish.mondlanguage.runtime

import com.intellij.openapi.Disposable
import com.intellij.openapi.components.Service
import com.intellij.openapi.project.Project
import com.intellij.openapi.wm.ToolWindow
import com.intellij.openapi.wm.ToolWindowFactory
import com.intellij.ui.content.ContentFactory
import cool.nofish.mondlanguage.MondI18n
import java.awt.BorderLayout
import java.io.File
import javax.swing.JButton
import javax.swing.JComponent
import javax.swing.JPanel
import javax.swing.JScrollPane
import javax.swing.JTextArea
import javax.swing.JTextField
import javax.swing.SwingUtilities

/** Project-scoped REPL process and its tool-window component. */
@Service(Service.Level.PROJECT)
class MondReplManager(private val project: Project) : Disposable {
    private var process: Process? = null
    private var component: JPanel? = null
    private var workingDirectory: String? = null
    private val output = JTextArea().apply { isEditable = false }

    companion object {
        @JvmStatic
        fun getInstance(project: Project): MondReplManager = project.getService(MondReplManager::class.java)
    }

    fun getComponent(): JComponent {
        component?.let { return it }
        val input = JTextField()
        val send = JButton(MondI18n.message("repl.send"))
        send.addActionListener { execute(input.text); input.text = "" }
        input.addActionListener { execute(input.text); input.text = "" }

        val bottom = JPanel(BorderLayout())
        bottom.add(input, BorderLayout.CENTER)
        bottom.add(send, BorderLayout.EAST)

        val panel = JPanel(BorderLayout())
        panel.add(JScrollPane(output), BorderLayout.CENTER)
        panel.add(bottom, BorderLayout.SOUTH)
        component = panel
        return panel
    }

    fun setWorkingDirectory(directory: String) {
        workingDirectory = directory
        append(MondI18n.message("repl.directory", directory))
    }

    fun execute(command: String) {
        if (command.isBlank()) return
        append("> $command")
        val active = process ?: startProcess() ?: return
        try {
            active.outputStream.write((command + "\n").toByteArray(Charsets.UTF_8))
            active.outputStream.flush()
        } catch (e: Exception) {
            append(MondI18n.message("repl.error", e.message ?: ""))
            stop()
        }
    }

    fun stop() {
        process?.destroy()
        process = null
        append(MondI18n.message("repl.stopped"))
    }

    private fun startProcess(): Process? {
        val settings = MondRuntimeSettings.getInstance(project)
        val executable = settings.getInterpreterPath()
        if (executable.isBlank()) {
            append(MondI18n.message("repl.no.interpreter"))
            return null
        }
        val arguments = settings.getReplArguments().split(Regex("\\s+")).filter { it.isNotEmpty() }
        return try {
            val builder = ProcessBuilder(listOf(executable) + arguments)
            builder.redirectErrorStream(true)
            workingDirectory?.let { builder.directory(File(it)) }
            val started = builder.start()
            process = started
            append(MondI18n.message("repl.started"))
            Thread {
                try {
                    started.inputStream.bufferedReader(Charsets.UTF_8).use { reader ->
                        reader.lineSequence().forEach { line -> append(line) }
                    }
                } catch (_: Exception) {
                    // Process terminated; the stream reader simply ends.
                }
            }.apply { isDaemon = true }.start()
            started
        } catch (e: Exception) {
            append(MondI18n.message("repl.error", e.message ?: ""))
            null
        }
    }

    private fun append(line: String) {
        SwingUtilities.invokeLater {
            output.append(line)
            output.append("\n")
        }
    }

    override fun dispose() {
        process?.destroy()
        process = null
    }
}

class MondReplToolWindowFactory : ToolWindowFactory {
    override fun createToolWindowContent(project: Project, toolWindow: ToolWindow) {
        val manager = MondReplManager.getInstance(project)
        val content = ContentFactory.getInstance().createContent(manager.getComponent(), null, false)
        toolWindow.contentManager.addContent(content)
    }
}
