package cool.nofish.mondlanguage.unity

import com.intellij.openapi.actionSystem.AnAction
import com.intellij.openapi.actionSystem.AnActionEvent
import com.intellij.openapi.actionSystem.CommonDataKeys
import com.intellij.openapi.application.WriteAction
import com.intellij.openapi.fileEditor.FileEditorManager
import com.intellij.openapi.fileEditor.FileEditorOpenRequest
import com.intellij.openapi.project.Project
import com.intellij.openapi.ui.Messages
import com.intellij.openapi.vfs.LocalFileSystem
import com.intellij.openapi.vfs.VirtualFile
import com.intellij.psi.PsiDirectory
import com.intellij.psi.search.FilenameIndex
import com.intellij.psi.search.GlobalSearchScope
import com.intellij.psi.PsiFileFactory
import com.intellij.psi.PsiManager
import cool.nofish.mondlanguage.MondFileType
import cool.nofish.mondlanguage.MondI18n
import cool.nofish.mondlanguage.runtime.MondRuntimeSettings

/** Detects Unity projects and exposes their `Assets` tree to the Mond module index. */
object MondUnitySupport {
    @JvmStatic
    fun isUnityProject(project: Project): Boolean = getAssetsDirectory(project) != null

    @JvmStatic
    fun getAssetsDirectory(project: Project): VirtualFile? {
        val runtime = MondRuntimeSettings.getInstance(project)
        if (!runtime.isUnityIntegrationEnabled()) return null
        for (version in FilenameIndex.getVirtualFilesByName("ProjectVersion.txt", GlobalSearchScope.allScope(project))) {
            val projectSettings = version.parent ?: continue
            if (projectSettings.name != "ProjectSettings") continue
            val assets = projectSettings.parent?.findChild("Assets") ?: continue
            return assets
        }
        val base = project.basePath ?: return null
        val root = LocalFileSystem.getInstance().findFileByPath(base.replace('\\', '/')) ?: return null
        val projectSettings = root.findChild("ProjectSettings") ?: return null
        if (projectSettings.findChild("ProjectVersion.txt") == null) return null
        return root.findChild("Assets")
    }

    @JvmStatic
    fun createScript(project: Project, directory: VirtualFile, name: String): VirtualFile? {
        val fileName = if (name.endsWith(".mnd") || name.endsWith(".mond")) name else "$name.mnd"
        val template = MondI18n.message("unity.script.template")
        val psiDirectory: PsiDirectory = PsiManager.getInstance(project).findDirectory(directory) ?: return null
        val created = WriteAction.compute<com.intellij.psi.PsiFile, RuntimeException> {
            val file = PsiFileFactory.getInstance(project).createFileFromText(fileName, MondFileType.INSTANCE, template)
            psiDirectory.add(file) as com.intellij.psi.PsiFile
        }
        val virtual = created.virtualFile ?: return null
        FileEditorManager.getInstance(project).requestOpenFile(
            virtual,
            FileEditorOpenRequest.defaults().withRequestFocus(true)
        )
        return virtual
    }
}

/** Project view action that adds a Mond script template under `Assets`. */
class MondNewUnityScriptAction : AnAction() {
    override fun update(event: AnActionEvent) {
        event.presentation.text = MondI18n.message("unity.new.script")
        val project = event.project
        val directory = event.getData(CommonDataKeys.VIRTUAL_FILE)
        event.presentation.isEnabledAndVisible = project != null && directory != null && isUnderAssets(project, directory)
    }

    override fun actionPerformed(event: AnActionEvent) {
        val project = event.project ?: return
        val directory = event.getData(CommonDataKeys.VIRTUAL_FILE) ?: return
        val name = Messages.showInputDialog(
            project,
            MondI18n.message("unity.new.script.prompt"),
            MondI18n.message("unity.new.script"),
            null,
            "NewScript",
            null
        ) ?: return
        if (name.isNotBlank()) MondUnitySupport.createScript(project, directory, name.trim())
    }

    private fun isUnderAssets(project: Project, directory: VirtualFile): Boolean {
        val assets = MondUnitySupport.getAssetsDirectory(project) ?: return false
        return directory == assets || VfsUtil.isAncestor(assets, directory, false)
    }
}

private object VfsUtil {
    fun isAncestor(root: VirtualFile, child: VirtualFile, strict: Boolean): Boolean {
        var current: VirtualFile? = child
        while (current != null) {
            if (current == root) return true
            current = current.parent
        }
        return false
    }
}
