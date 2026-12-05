package cool.nofish.mondlanguage.intentions

import com.intellij.codeInsight.intention.impl.BaseIntentionAction
import com.intellij.openapi.command.WriteCommandAction
import com.intellij.openapi.editor.Document
import com.intellij.openapi.editor.Editor
import com.intellij.openapi.project.Project
import com.intellij.psi.PsiDocumentManager
import com.intellij.psi.PsiElement
import com.intellij.psi.PsiFile
import com.intellij.psi.tree.IElementType
import cool.nofish.mondlanguage.MondModuleIndex
import cool.nofish.mondlanguage.psi.MondTypes
import org.jetbrains.annotations.NotNull
import org.jetbrains.annotations.Nullable

/**
 * Adds the `export` modifier to a top level declaration that supports it.
 */
class MondExportIntention : BaseIntentionAction() {

    companion object {
        private val EXPORTABLE: Set<IElementType> = setOf(
            MondTypes.FUNCTION_DECLARATION,
            MondTypes.SEQ_DECLARATION,
            MondTypes.UDO_DECLARATION,
            MondTypes.CONST_DECLARATION
        )

        private fun exportableAt(@NotNull file: PsiFile, offset: Int): PsiElement? {
            var element: PsiElement? = file.findElementAt(offset)
            if (element == null && offset > 0) {
                element = file.findElementAt(offset - 1)
            }
            while (element != null && element !is PsiFile) {
                if (element.getNode() != null && EXPORTABLE.contains(element.getNode().getElementType())) {
                    // Only the innermost declaration matters; a nested declaration is not exportable.
                    return if (isTopLevel(element) && !MondModuleIndex.isExportedDeclaration(element)) {
                        element
                    } else {
                        null
                    }
                }
                element = element.getParent()
            }
            return null
        }

        private fun isTopLevel(@NotNull declaration: PsiElement): Boolean {
            var current: PsiElement? = declaration.getParent()
            while (current != null && current.getNode() != null) {
                if (current is PsiFile) {
                    return true
                }
                val type = current.getNode().getElementType()
                if (type !== MondTypes.STATEMENT && type !== MondTypes.DECORATOR_STATEMENT
                    && type !== MondTypes.EXPORT_STATEMENT
                ) {
                    return false
                }
                current = current.getParent()
            }
            return false
        }
    }

    @NotNull
    override fun getText(): String = "Add 'export' modifier"

    @NotNull
    override fun getFamilyName(): String = "Add Mond export modifier"

    override fun isAvailable(
        @NotNull project: Project,
        @Nullable editor: Editor?,
        @Nullable file: PsiFile?
    ): Boolean {
        if (editor == null || file == null) {
            return false
        }
        return exportableAt(file, editor.getCaretModel().getOffset()) != null
    }

    override fun invoke(@NotNull project: Project, @Nullable editor: Editor?, @NotNull file: PsiFile) {
        if (editor == null) {
            return
        }
        val declaration = exportableAt(file, editor.getCaretModel().getOffset()) ?: return
        val document: Document = editor.getDocument()
        val offset = declaration.getTextRange().getStartOffset()
        WriteCommandAction.runWriteCommandAction(project, getText(), null, {
            document.insertString(offset, "export ")
            PsiDocumentManager.getInstance(project).commitDocument(document)
        }, file)
    }
}
