package cool.nofish.mondlanguage

import com.intellij.codeInsight.intention.impl.BaseIntentionAction
import com.intellij.openapi.application.WriteAction
import com.intellij.openapi.editor.Editor
import com.intellij.openapi.project.Project
import com.intellij.psi.PsiDirectory
import com.intellij.psi.PsiElement
import com.intellij.psi.PsiFile
import com.intellij.psi.PsiFileFactory

class MondCreateModuleQuickFix(
    private val context: PsiElement,
    moduleName: String
) : BaseIntentionAction() {
    private val fileName: String = MondUtil.moduleFileName(moduleName)

    init {
        setText("Create module '$fileName'")
    }

    override fun getFamilyName(): String = "Create Mond module"

    override fun isAvailable(project: Project, editor: Editor?, file: PsiFile?): Boolean =
        context.isValid && context.getContainingFile() != null

    override fun invoke(project: Project, editor: Editor?, file: PsiFile) {
        val containingFile = context.getContainingFile() ?: return
        val directory = containingFile.getContainingDirectory() ?: return
        WriteAction.run<RuntimeException> {
            if (directory.findFile(fileName) == null) {
                val created = PsiFileFactory.getInstance(project)
                    .createFileFromText(fileName, MondFileType.INSTANCE, "")
                directory.add(created)
            }
        }
    }
}
