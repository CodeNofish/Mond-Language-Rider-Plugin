package cool.nofish.mondlanguage.completion

import com.intellij.openapi.command.WriteCommandAction
import com.intellij.openapi.editor.Editor
import com.intellij.openapi.project.Project
import com.intellij.psi.PsiDocumentManager
import com.intellij.psi.PsiElement
import com.intellij.psi.PsiFile
import com.intellij.psi.codeStyle.CodeStyleManager
import com.intellij.psi.util.PsiTreeUtil
import cool.nofish.mondlanguage.MondModuleIndex
import cool.nofish.mondlanguage.psi.MondFromImportStatement
import cool.nofish.mondlanguage.psi.MondImportBindings
import cool.nofish.mondlanguage.psi.MondImportStatement
import cool.nofish.mondlanguage.psi.MondModuleReference

/**
 * Document level import insertion, kept free of completion plumbing so it can be unit tested directly.
 *
 * <p>Existing `from X import { ... }}` statements are extended in place, otherwise the new statement is
 * written after the last import. Repeating the same insertion is a no-op.
 */
object MondImportInsertion {
    @JvmStatic
    fun insert(file: PsiFile, symbol: String, moduleReference: String, editor: Editor?) {
        val project: Project = file.project
        val document = PsiDocumentManager.getInstance(project).getDocument(file) ?: return
        val reference = moduleReference.trim()
        if (reference.isEmpty()) return

        WriteCommandAction.runWriteCommandAction(project) {
            val existing = findFromImport(file, reference)
            if (existing != null) {
                if (hasBinding(existing, symbol)) return@runWriteCommandAction
                val replacement = mergeBinding(existing.text, symbol) ?: return@runWriteCommandAction
                document.replaceString(existing.textRange.startOffset, existing.textRange.endOffset, replacement)
            } else {
                val offset = insertionOffset(file)
                val statement = "from $reference import { $symbol };"
                val emptyFile = file.textLength == 0
                val text = if (offset == 0) {
                    "$statement\n${if (emptyFile) "" else "\n"}"
                } else {
                    "\n$statement\n"
                }
                document.insertString(offset, text)
                if (editor != null) {
                    editor.caretModel.moveToOffset(offset + ("\n$statement").length)
                }
            }
            PsiDocumentManager.getInstance(project).commitDocument(document)
            CodeStyleManager.getInstance(project).reformat(file)
        }
    }

    private fun findFromImport(file: PsiFile, reference: String): MondFromImportStatement? {
        val targets = HashSet<String>()
        for (module in MondModuleIndex.resolveModule(file, reference)) {
            val virtualFile = module.virtualFile
            if (virtualFile != null) targets.add(virtualFile.path)
        }
        val normalized = MondModuleIndex.normalizeModuleName(reference)
        for (statement in PsiTreeUtil.findChildrenOfType(file, MondFromImportStatement::class.java)) {
            val moduleReference = PsiTreeUtil.findChildOfType(statement, MondModuleReference::class.java)
                    ?: continue
            if (MondModuleIndex.moduleName(moduleReference) == normalized) return statement
            if (targets.isEmpty()) continue
            for (module in MondModuleIndex.resolveModule(file, MondModuleIndex.moduleName(moduleReference))) {
                val virtualFile = module.virtualFile
                if (virtualFile != null && targets.contains(virtualFile.path)) return statement
            }
        }
        return null
    }

    private fun hasBinding(statement: MondFromImportStatement, symbol: String): Boolean {
        val bindings = PsiTreeUtil.findChildOfType(statement, MondImportBindings::class.java) ?: return false
        for (field in bindings.destructFieldList) {
            for (binding in field.namedBindingList) {
                if (symbol == binding.name) return true
            }
        }
        return false
    }

    private fun mergeBinding(statementText: String, symbol: String): String? {
        val brace = statementText.lastIndexOf('}')
        if (brace < 0) return null
        val before = statementText.substring(0, brace).trimEnd()
        val separator = if (before.endsWith("{")) " " else ", "
        return before + separator + symbol + " " + statementText.substring(brace)
    }

    private fun insertionOffset(file: PsiFile): Int {
        var offset = 0
        for (statement in PsiTreeUtil.findChildrenOfType(file, MondImportStatement::class.java)) {
            offset = maxOf(offset, endOffset(statement))
        }
        for (statement in PsiTreeUtil.findChildrenOfType(file, MondFromImportStatement::class.java)) {
            offset = maxOf(offset, endOffset(statement))
        }
        return offset
    }

    private fun endOffset(element: PsiElement): Int = element.textRange?.endOffset ?: 0
}
