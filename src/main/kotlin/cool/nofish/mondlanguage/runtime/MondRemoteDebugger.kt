package cool.nofish.mondlanguage.runtime

import com.intellij.icons.AllIcons
import com.intellij.openapi.Disposable
import com.intellij.openapi.components.Service
import com.intellij.openapi.project.Project
import com.intellij.openapi.wm.ToolWindow
import com.intellij.openapi.wm.ToolWindowFactory
import com.intellij.psi.PsiElement
import com.intellij.codeInsight.daemon.RelatedItemLineMarkerInfo
import com.intellij.codeInsight.daemon.RelatedItemLineMarkerProvider
import com.intellij.codeInsight.navigation.NavigationGutterIconBuilder
import com.intellij.ui.content.ContentFactory
import cool.nofish.mondlanguage.MondI18n
import cool.nofish.mondlanguage.psi.MondTypes
import java.awt.BorderLayout
import java.net.InetSocketAddress
import java.net.Socket
import java.util.Collections
import javax.swing.JButton
import javax.swing.JComponent
import javax.swing.JLabel
import javax.swing.JPanel
import javax.swing.JScrollPane
import javax.swing.JSplitPane
import javax.swing.JTextArea
import javax.swing.SwingUtilities
import javax.swing.Timer

@Service(Service.Level.PROJECT)
class MondRemoteDebugger(private val project: Project) : Disposable {
    private var socket: Socket? = null
    private val messages = Collections.synchronizedList(mutableListOf<String>())

    @Volatile
    var connected: Boolean = false
        private set

    companion object {
        @JvmStatic
        fun getInstance(project: Project): MondRemoteDebugger = project.getService(MondRemoteDebugger::class.java)
    }

    fun connect(): Boolean {
        if (connected) return true
        val port = MondRuntimeSettings.getInstance(project).getDebuggerPort()
        return try {
            val client = Socket()
            client.connect(InetSocketAddress("127.0.0.1", port), 3000)
            socket = client
            connected = true
            post(MondI18n.message("debug.connected", port))
            Thread {
                try {
                    client.getInputStream().bufferedReader(Charsets.UTF_8).use { reader ->
                        reader.lineSequence().forEach { post(it) }
                    }
                } catch (_: Exception) {
                    // Connection closed by the debuggee.
                } finally {
                    disconnect()
                }
            }.apply { isDaemon = true }.start()
            true
        } catch (e: Exception) {
            post(MondI18n.message("debug.error", e.message ?: ""))
            false
        }
    }

    fun disconnect() {
        try {
            socket?.close()
        } catch (_: Exception) {
            // Ignore close failures.
        }
        socket = null
        if (connected) post(MondI18n.message("debug.disconnected"))
        connected = false
    }

    fun send(command: String) {
        val client = socket
        if (!connected || client == null) {
            post(MondI18n.message("debug.not.connected"))
            return
        }
        try {
            client.outputStream.write((command + "\n").toByteArray(Charsets.UTF_8))
            client.outputStream.flush()
            post("> $command")
        } catch (e: Exception) {
            post(MondI18n.message("debug.error", e.message ?: ""))
            disconnect()
        }
    }

    fun drainMessages(): List<String> = synchronized(messages) {
        val copy = messages.toList()
        messages.clear()
        copy
    }

    private fun post(message: String) {
        synchronized(messages) { messages.add(message) }
    }

    override fun dispose() {
        disconnect()
    }
}

class MondDebuggerToolWindowFactory : ToolWindowFactory {
    override fun createToolWindowContent(project: Project, toolWindow: ToolWindow) {
        val debugger = MondRemoteDebugger.getInstance(project)
        val events = JTextArea().apply { isEditable = false }
        val variables = JTextArea().apply { isEditable = false }
        val stack = JTextArea().apply { isEditable = false }

        val status = JLabel()
        val buttons = JPanel()
        buttons.add(JButton(MondI18n.message("debug.connect")).apply {
            addActionListener { debugger.connect() }
        })
        buttons.add(JButton(MondI18n.message("debug.disconnect")).apply {
            addActionListener { debugger.disconnect() }
        })
        buttons.add(JButton(MondI18n.message("debug.pause")).apply {
            addActionListener { debugger.send("pause") }
        })
        buttons.add(JButton(MondI18n.message("debug.resume")).apply {
            addActionListener { debugger.send("resume") }
        })
        buttons.add(JButton(MondI18n.message("debug.step.into")).apply {
            addActionListener { debugger.send("stepInto") }
        })
        buttons.add(JButton(MondI18n.message("debug.step.over")).apply {
            addActionListener { debugger.send("stepOver") }
        })

        val statePanel = JPanel(BorderLayout())
        statePanel.add(JScrollPane(variables), BorderLayout.WEST)
        statePanel.add(JScrollPane(stack), BorderLayout.CENTER)

        val root = JPanel(BorderLayout())
        root.add(status, BorderLayout.NORTH)
        root.add(buttons, BorderLayout.CENTER)
        root.add(JSplitPane(JSplitPane.VERTICAL_SPLIT, JScrollPane(events), statePanel), BorderLayout.SOUTH)

        val timer = Timer(400) {
            status.text = if (debugger.connected) MondI18n.message("debug.status.on") else MondI18n.message("debug.status.off")
            for (line in debugger.drainMessages()) {
                when {
                    line.startsWith("vars:") -> variables.append(line.removePrefix("vars:").trim() + "\n")
                    line.startsWith("stack:") -> stack.append(line.removePrefix("stack:").trim() + "\n")
                    else -> events.append(line + "\n")
                }
            }
        }
        timer.isCoalesce = true
        timer.start()

        val content = ContentFactory.getInstance().createContent(root, null, false)
        content.setDisposer { timer.stop() }
        toolWindow.contentManager.addContent(content)
    }
}

/** Marks `debugger;` statements so paused scripts are easy to spot. */
class MondDebuggerLineMarkerProvider : RelatedItemLineMarkerProvider() {
    override fun collectNavigationMarkers(
        element: PsiElement,
        result: MutableCollection<in RelatedItemLineMarkerInfo<*>>
    ) {
        if (element.node?.elementType != MondTypes.DEBUGGER) return
        result.add(
            NavigationGutterIconBuilder.create(AllIcons.Debugger.Db_set_breakpoint)
                .setTarget(element)
                .setTooltipText(MondI18n.message("debug.breakpoint.marker"))
                .createLineMarkerInfo(element)
        )
    }
}
