package cool.nofish.mondlanguage.hints

import com.intellij.openapi.editor.Document
import com.intellij.openapi.vfs.VirtualFile
import com.intellij.psi.PsiDocumentManager
import com.intellij.psi.PsiElement
import com.intellij.psi.PsiFile
import com.intellij.psi.PsiReference
import com.intellij.psi.tree.IElementType
import com.intellij.psi.util.PsiTreeUtil
import cool.nofish.mondlanguage.MondI18n
import cool.nofish.mondlanguage.MondScopeResolver
import cool.nofish.mondlanguage.MondSymbol
import cool.nofish.mondlanguage.MondUtil
import cool.nofish.mondlanguage.psi.MondArgument
import cool.nofish.mondlanguage.psi.MondArgumentList
import cool.nofish.mondlanguage.psi.MondConstBinding
import cool.nofish.mondlanguage.psi.MondExpression
import cool.nofish.mondlanguage.psi.MondFunctionDeclaration
import cool.nofish.mondlanguage.psi.MondParameter
import cool.nofish.mondlanguage.psi.MondParameterList
import cool.nofish.mondlanguage.psi.MondSeqDeclaration
import cool.nofish.mondlanguage.psi.MondTypes
import cool.nofish.mondlanguage.psi.MondUdoDeclaration
import cool.nofish.mondlanguage.psi.MondVarBinding
import org.jetbrains.annotations.NotNull
import org.jetbrains.annotations.Nullable

/**
 * Pure calculation layer for inlay hints. Kept free of UI/editor dependencies so that it can be
 * unit tested directly. Mond is dynamically typed, so no type inference is attempted: only
 * parameter names and literal value kinds are reported.
 */
object MondInlayHintComputer {

    /** A single hint at an absolute offset inside the file. */
    class HintData(
        private val hintOffset: Int,
        @NotNull private val hintText: String,
        @NotNull private val hintTooltip: String
    ) {
        fun offset(): Int = hintOffset

        @NotNull
        fun text(): String = hintText

        @NotNull
        fun tooltip(): String = hintTooltip

        override fun equals(other: Any?): Boolean {
            if (this === other) return true
            if (other !is HintData) return false
            return hintOffset == other.hintOffset && hintText == other.hintText && hintTooltip == other.hintTooltip
        }

        override fun hashCode(): Int {
            var result = hintOffset
            result = 31 * result + hintText.hashCode()
            result = 31 * result + hintTooltip.hashCode()
            return result
        }

        override fun toString(): String =
            "HintData[offset=$hintOffset, text=$hintText, tooltip=$hintTooltip]"
    }

    private const val MAX_FILE_SIZE = 1024L * 1024L
    private const val MAX_LINE_COUNT = 20_000

    @JvmStatic
    fun isTooLarge(@Nullable file: PsiFile?): Boolean {
        if (file == null) {
            return true
        }
        val virtualFile: VirtualFile? = file.getVirtualFile()
        if (virtualFile != null && virtualFile.getLength() > MAX_FILE_SIZE) {
            return true
        }
        val document: Document? = PsiDocumentManager.getInstance(file.getProject()).getDocument(file)
        return document != null && document.getLineCount() > MAX_LINE_COUNT
    }

    /**
     * Parameter name hints for every call in the file.
     */
    @JvmStatic
    @NotNull
    fun parameterHints(@NotNull file: PsiFile): List<HintData> {
        if (isTooLarge(file)) {
            return emptyList()
        }
        val result = ArrayList<HintData>()
        for (list in PsiTreeUtil.findChildrenOfType(file, MondArgumentList::class.java)) {
            result.addAll(parameterHintsForArgumentList(list))
        }
        return result
    }

    /**
     * Parameter name hints for a single argument list. Returns an empty list when the callee is not a
     * plain identifier, cannot be resolved, or the argument count exceeds the parameter count.
     */
    @JvmStatic
    @NotNull
    fun parameterHintsForArgumentList(@NotNull argumentList: PsiElement): List<HintData> {
        if (argumentList.getNode() == null
            || argumentList.getNode().getElementType() !== MondTypes.ARGUMENT_LIST
        ) {
            return emptyList()
        }
        val list = argumentList as? MondArgumentList ?: return emptyList()
        val lparen = PsiTreeUtil.prevVisibleLeaf(list)
        if (lparen == null || lparen.getNode() == null
            || lparen.getNode().getElementType() !== MondTypes.LPAREN
        ) {
            return emptyList()
        }
        val callee = PsiTreeUtil.prevVisibleLeaf(lparen) ?: return emptyList()
        if (!isSimpleIdentifier(callee)) {
            return emptyList()
        }
        val beforeCallee = PsiTreeUtil.prevVisibleLeaf(callee)
        if (beforeCallee != null && beforeCallee.getNode() != null) {
            val beforeType = beforeCallee.getNode().getElementType()
            if (beforeType === MondTypes.DOT || beforeType === MondTypes.RBRACKET
                || beforeType === MondTypes.RPAREN || beforeType === MondTypes.RBRACE
            ) {
                // Method calls and computed callees are intentionally skipped.
                return emptyList()
            }
        }
        val parameters = parameterListOfCallee(callee)
            ?: return emptyList()
        val declared: List<MondParameter> = parameters.getParameterList()
        val arguments: List<MondArgument> = list.getArgumentList()
        if (arguments.isEmpty() || arguments.size > declared.size) {
            return emptyList()
        }
        val result = ArrayList<HintData>()
        for (i in arguments.indices) {
            val argument: PsiElement = arguments[i]
            val name = MondUtil.nameOf(declared[i])
            if (name == null || name.isEmpty()) {
                continue
            }
            if (isSameIdentifier(argument, name) || isNamedArgument(argument)) {
                continue
            }
            result.add(
                HintData(
                    argument.getTextRange().getStartOffset(),
                    name + ":",
                    MondI18n.message("hint.parameter", name)
                )
            )
        }
        return result
    }

    /**
     * Literal value kind hints for `var`/`const` initializers with a single literal value.
     */
    @JvmStatic
    @NotNull
    fun literalKindHints(@NotNull file: PsiFile): List<HintData> {
        if (isTooLarge(file)) {
            return emptyList()
        }
        val result = ArrayList<HintData>()
        for (binding in PsiTreeUtil.findChildrenOfType(file, MondVarBinding::class.java)) {
            addLiteralHint(binding.getExpression(), result)
        }
        for (binding in PsiTreeUtil.findChildrenOfType(file, MondConstBinding::class.java)) {
            addLiteralHint(binding.getExpression(), result)
        }
        result.sortBy { it.offset() }
        return result
    }

    private fun addLiteralHint(@Nullable expression: PsiElement?, result: MutableList<HintData>) {
        if (expression !is MondExpression) {
            return
        }
        val kind = literalKind(expression) ?: return
        val localizedKind = MondI18n.message("hint.kind.$kind")
        result.add(
            HintData(
                expression.getTextRange().getEndOffset(),
                ": $localizedKind",
                MondI18n.message("hint.literal.kind", localizedKind)
            )
        )
    }

    private fun literalKind(@NotNull expression: PsiElement): String? {
        val node = expression.getNode() ?: return null
        val first = node.getFirstChildNode() ?: return null
        if (node.getLastChildNode() !== first) {
            return null
        }
        val type: IElementType = first.getElementType()
        return when (type) {
            MondTypes.NUMBER, MondTypes.NAN, MondTypes.INFINITY -> "number"
            MondTypes.STRING -> "string"
            MondTypes.TRUE, MondTypes.FALSE -> "bool"
            MondTypes.NULL -> "null"
            MondTypes.UNDEFINED -> "undefined"
            MondTypes.ARRAY_INITIALIZER -> "array"
            MondTypes.OBJECT_INITIALIZER -> "object"
            MondTypes.FUNCTION_EXPRESSION, MondTypes.ARROW_EXPRESSION -> "function"
            MondTypes.SEQ_EXPRESSION -> "seq"
            else -> null
        }
    }

    private fun isSimpleIdentifier(@Nullable element: PsiElement?): Boolean {
        return element != null && element.getNode() != null
            && element.getNode().getElementType() === MondTypes.IDENTIFIER
    }

    private fun isSameIdentifier(@NotNull argument: PsiElement, @NotNull name: String): Boolean {
        if (name != argument.getText()) {
            return false
        }
        val first = PsiTreeUtil.getDeepestFirst(argument) ?: return false
        return isSimpleIdentifier(first) && first.getTextLength() == argument.getTextLength()
    }

    private fun isNamedArgument(@NotNull argument: PsiElement): Boolean {
        val first = PsiTreeUtil.getDeepestFirst(argument) ?: return false
        if (!isSimpleIdentifier(first)) {
            return false
        }
        val next = PsiTreeUtil.nextVisibleLeaf(first)
        return next != null && next.getNode() != null
            && next.getNode().getElementType() === MondTypes.COLON
    }

    /**
     * Resolves the callee through the language scope rules (leaf elements do not expose
     * [PsiElement.getReference] in this plugin), then falls back to the reference API.
     */
    private fun parameterListOfCallee(@NotNull callee: PsiElement): MondParameterList? {
        val name = callee.getText()
        if (name.isEmpty()) {
            return null
        }
        for (symbol in MondScopeResolver.resolve(callee, name)) {
            val kind = symbol.kind()
            if (kind != MondSymbol.Kind.FUNCTION && kind != MondSymbol.Kind.SEQ
                && kind != MondSymbol.Kind.UDO
            ) {
                continue
            }
            val parameters = parameterListOf(symbol.declaration())
            if (parameters != null) {
                return parameters
            }
        }
        val reference: PsiReference? = callee.getReference()
        val target = reference?.resolve()
        return parameterListOf(target)
    }

    private fun parameterListOf(@Nullable target: PsiElement?): MondParameterList? {
        return when (target) {
            is MondFunctionDeclaration -> target.getParameterList()
            is MondSeqDeclaration -> target.getParameterList()
            is MondUdoDeclaration -> target.getParameterList()
            else -> null
        }
    }
}
