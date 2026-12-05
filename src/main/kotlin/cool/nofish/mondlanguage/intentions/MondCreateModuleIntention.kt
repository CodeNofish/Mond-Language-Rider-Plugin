package cool.nofish.mondlanguage.intentions

import com.intellij.codeInsight.intention.impl.BaseIntentionAction
import com.intellij.openapi.editor.Editor
import com.intellij.openapi.project.Project
import com.intellij.psi.PsiElement
import com.intellij.psi.PsiFile
import cool.nofish.mondlanguage.MondCreateModuleQuickFix
import cool.nofish.mondlanguage.MondModuleIndex
import cool.nofish.mondlanguage.MondUtil
import cool.nofish.mondlanguage.psi.MondTypes
import org.jetbrains.annotations.NotNull
import org.jetbrains.annotations.Nullable

/**
 * Creates an empty module file for an unresolved `import` / `from` reference.
 */
class MondCreateModuleIntention : BaseIntentionAction() {

    @Volatile
    private var moduleName: String = ""

    @NotNull
    override fun getText(): String =
        if (moduleName.isEmpty()) "Create module file" else "Create module '$moduleName'"

    @NotNull
    override fun getFamilyName(): String = "Create Mond module file"

    override fun isAvailable(
        @NotNull project: Project,
        @Nullable editor: Editor?,
        @Nullable file: PsiFile?
    ): Boolean {
        if (editor == null || file == null) {
            return false
        }
        val reference = moduleReferenceAt(file, editor.getCaretModel().getOffset()) ?: return false
        val name = MondUtil.moduleFileName(MondModuleIndex.moduleName(reference))
        if (MondModuleIndex.resolveModule(reference, name).isNotEmpty()) {
            return false
        }
        moduleName = name
        return true
    }

    override fun invoke(@NotNull project: Project, @Nullable editor: Editor?, @NotNull file: PsiFile) {
        if (editor == null) {
            return
        }
        val reference = moduleReferenceAt(file, editor.getCaretModel().getOffset()) ?: return
        MondCreateModuleQuickFix(reference, MondModuleIndex.moduleName(reference))
            .invoke(project, editor, file)
    }

    companion object {
        private fun moduleReferenceAt(@NotNull file: PsiFile, offset: Int): PsiElement? {
            var element: PsiElement? = file.findElementAt(offset)
            if (element == null && offset > 0) {
                element = file.findElementAt(offset - 1)
            }
            while (element != null && element !is PsiFile) {
                if (element.getNode() != null
                    && element.getNode().getElementType() === MondTypes.MODULE_REFERENCE
                    && MondModuleIndex.moduleName(element).length > 0
                ) {
                    return element
                }
                element = element.getParent()
            }
            return null
        }
    }
}
