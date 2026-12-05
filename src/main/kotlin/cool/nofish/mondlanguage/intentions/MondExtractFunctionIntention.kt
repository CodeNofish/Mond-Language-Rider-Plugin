package cool.nofish.mondlanguage.intentions

import com.intellij.codeInsight.intention.impl.BaseIntentionAction
import com.intellij.openapi.command.WriteCommandAction
import com.intellij.openapi.editor.Document
import com.intellij.openapi.editor.Editor
import com.intellij.openapi.project.Project
import com.intellij.openapi.util.TextRange
import com.intellij.psi.PsiDocumentManager
import com.intellij.psi.PsiElement
import com.intellij.psi.PsiFile
import com.intellij.psi.tree.IElementType
import com.intellij.psi.util.PsiTreeUtil
import cool.nofish.mondlanguage.MondScopeResolver
import cool.nofish.mondlanguage.MondSymbol
import cool.nofish.mondlanguage.MondUtil
import cool.nofish.mondlanguage.psi.MondBlock
import cool.nofish.mondlanguage.psi.MondTypes
import org.jetbrains.annotations.NotNull
import org.jetbrains.annotations.Nullable

/**
 * Extracts the selected statements into a new top level function and replaces the selection
 * with a call. Free variables become parameters; anything the intention cannot handle safely
 * makes it unavailable instead of producing broken code.
 */
class MondExtractFunctionIntention : BaseIntentionAction() {

    private class Plan(
        private val planRange: TextRange,
        private val planFunctionName: String,
        private val planParameters: List<String>,
        private val planAnchorEnd: Int
    ) {
        fun range(): TextRange = planRange

        @NotNull
        fun functionName(): String = planFunctionName

        @NotNull
        fun parameters(): List<String> = planParameters

        fun anchorEnd(): Int = planAnchorEnd
    }

    companion object {
        private val FLOW_CONTROL: Set<IElementType> = setOf(
            MondTypes.RETURN, MondTypes.YIELD, MondTypes.BREAK, MondTypes.CONTINUE
        )

        private const val MAX_PARAMETERS = 6

        @NotNull
        private fun functionText(@NotNull plan: Plan, @NotNull body: String): String {
            val builder = StringBuilder()
            builder.append("fun ").append(plan.functionName()).append('(')
                .append(plan.parameters().joinToString(", ")).append(") {\n")
            for (line in dedent(body).split("\n", limit = 0)) {
                if (line.isBlank()) {
                    builder.append('\n')
                } else {
                    builder.append("    ").append(line).append('\n')
                }
            }
            builder.append('}')
            return builder.toString()
        }

        @NotNull
        private fun dedent(@NotNull body: String): String {
            val lines = body.split("\n", limit = 0)
            var indent = Int.MAX_VALUE
            for (line in lines) {
                if (line.isBlank()) {
                    continue
                }
                var current = 0
                while (current < line.length && line[current] == ' ') {
                    current++
                }
                indent = minOf(indent, current)
            }
            if (indent == Int.MAX_VALUE || indent == 0) {
                return body
            }
            val result = StringBuilder()
            for (i in lines.indices) {
                val line = lines[i]
                result.append(if (line.length >= indent) line.substring(indent) else line.trimStart())
                if (i < lines.size - 1) {
                    result.append('\n')
                }
            }
            return result.toString()
        }

        @Nullable
        private fun plan(@Nullable editor: Editor?, @Nullable file: PsiFile?): Plan? {
            if (editor == null || file == null || !editor.getSelectionModel().hasSelection()) {
                return null
            }
            val start = editor.getSelectionModel().getSelectionStart()
            val end = editor.getSelectionModel().getSelectionEnd()
            if (start >= end) {
                return null
            }
            val range = TextRange.create(start, end)
            val startElement = file.findElementAt(start) ?: return null
            val endElement = file.findElementAt(maxOf(start, end - 1)) ?: return null
            val block = PsiTreeUtil.getParentOfType(startElement, MondBlock::class.java, false) ?: return null
            if (PsiTreeUtil.getParentOfType(endElement, MondBlock::class.java, false) !== block) {
                return null
            }
            val statements = ArrayList<PsiElement>()
            for (child in block.getChildren()) {
                if (child.getNode() == null || child.getNode().getElementType() !== MondTypes.STATEMENT
                    || child.getTextRange() == null || !overlaps(child.getTextRange(), range)
                ) {
                    continue
                }
                if (!range.contains(child.getTextRange())) {
                    return null
                }
                statements.add(child)
            }
            if (statements.isEmpty()) {
                return null
            }
            val selection = TextRange.create(
                statements[0].getTextRange().getStartOffset(),
                statements[statements.size - 1].getTextRange().getEndOffset()
            )
            if (containsFlowControl(block, selection)) {
                return null
            }
            val parameters = freeVariables(block, selection)
            if (parameters.size > MAX_PARAMETERS) {
                return null
            }
            val anchor = topLevelStatement(block) ?: return null
            val anchorRange = anchor.getTextRange() ?: return null
            return Plan(selection, uniqueName(block, "extracted"), parameters, anchorRange.getEndOffset())
        }

        private fun containsFlowControl(@NotNull block: MondBlock, @NotNull range: TextRange): Boolean {
            for (element in PsiTreeUtil.findChildrenOfType(block, PsiElement::class.java)) {
                val elementRange = element.getTextRange() ?: continue
                if (!range.contains(elementRange)) {
                    continue
                }
                if (element.getFirstChild() != null) {
                    continue
                }
                if (FLOW_CONTROL.contains(element.getNode().getElementType())) {
                    return true
                }
            }
            return false
        }

        @NotNull
        private fun freeVariables(@NotNull block: MondBlock, @NotNull range: TextRange): List<String> {
            val result = LinkedHashSet<String>()
            for (element in PsiTreeUtil.findChildrenOfType(block, PsiElement::class.java)) {
                val elementRange = element.getTextRange() ?: continue
                if (!range.contains(elementRange)) {
                    continue
                }
                if (element.getFirstChild() != null || element.getNode().getElementType() !== MondTypes.IDENTIFIER) {
                    continue
                }
                val name = element.getText()
                if (name.isEmpty() || MondUtil.isDeclarationName(element)
                    || MondUtil.isMemberAccess(element) || MondUtil.isObjectKey(element)
                    || MondUtil.isModuleName(element)
                ) {
                    continue
                }
                val symbols = MondScopeResolver.resolve(element, name)
                    .filter { symbol ->
                        symbol.kind() != MondSymbol.Kind.BUILTIN && symbol.declaration() != null
                    }
                if (symbols.isEmpty()) {
                    continue
                }
                val local = symbols.any { symbol ->
                    val declarationRange = symbol.declaration()?.getTextRange()
                    declarationRange != null && range.contains(declarationRange)
                }
                if (!local) {
                    result.add(name)
                }
            }
            return java.util.List.copyOf(result)
        }

        @NotNull
        private fun uniqueName(@NotNull context: PsiElement, @NotNull base: String): String {
            var candidate = base
            var index = 1
            while (MondScopeResolver.resolve(context, candidate).isNotEmpty()) {
                candidate = base + index
                index++
            }
            return candidate
        }

        @Nullable
        private fun topLevelStatement(@NotNull element: PsiElement): PsiElement? {
            var current: PsiElement? = element
            while (current != null && current.getNode() != null) {
                val parent = current.getParent()
                if (parent is PsiFile) {
                    return current
                }
                current = parent
            }
            return null
        }

        private fun overlaps(@NotNull candidate: TextRange, @NotNull range: TextRange): Boolean {
            return candidate.getStartOffset() < range.getEndOffset()
                && range.getStartOffset() < candidate.getEndOffset()
        }
    }

    @NotNull
    override fun getText(): String = "Extract function"

    @NotNull
    override fun getFamilyName(): String = "Extract Mond function"

    override fun isAvailable(
        @NotNull project: Project,
        @Nullable editor: Editor?,
        @Nullable file: PsiFile?
    ): Boolean = plan(editor, file) != null

    override fun invoke(@NotNull project: Project, @Nullable editor: Editor?, @NotNull file: PsiFile) {
        val extractionPlan = plan(editor, file) ?: return
        if (editor == null) {
            return
        }
        val document = editor.getDocument()
        val call = extractionPlan.functionName() + "(" + extractionPlan.parameters().joinToString(", ") + ");"
        val functionText = functionText(extractionPlan, document.getText(extractionPlan.range()))
        WriteCommandAction.runWriteCommandAction(project, getText(), null, {
            document.replaceString(
                extractionPlan.range().getStartOffset(),
                extractionPlan.range().getEndOffset(),
                call
            )
            val anchor = extractionPlan.anchorEnd() + call.length - extractionPlan.range().getLength()
            document.insertString(anchor, "\n\n$functionText")
            PsiDocumentManager.getInstance(project).commitDocument(document)
        }, file)
    }
}
