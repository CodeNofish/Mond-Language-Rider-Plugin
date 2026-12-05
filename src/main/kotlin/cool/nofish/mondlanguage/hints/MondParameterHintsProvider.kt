package cool.nofish.mondlanguage.hints

import com.intellij.codeInsight.hints.InlayInfo
import com.intellij.codeInsight.hints.InlayParameterHintsProvider
import com.intellij.psi.PsiElement
import com.intellij.psi.PsiFile
import com.intellij.psi.SyntaxTraverser
import cool.nofish.mondlanguage.psi.MondTypes
import org.jetbrains.annotations.NotNull

/**
 * Parameter name hints shown in front of call arguments. Shares the calculation logic with
 * [MondInlayHintComputer] so that both inlay flavors stay consistent.
 */
class MondParameterHintsProvider : InlayParameterHintsProvider {

    @NotNull
    override fun getParameterHints(@NotNull element: PsiElement): List<InlayInfo> {
        val file: PsiFile? = element.getContainingFile()
        if (file == null || MondInlayHintComputer.isTooLarge(file)) {
            return emptyList()
        }
        val hints = MondInlayHintComputer.parameterHintsForArgumentList(element)
        if (hints.isEmpty()) {
            return emptyList()
        }
        val result = ArrayList<InlayInfo>(hints.size)
        for (hint in hints) {
            result.add(InlayInfo(hint.text(), hint.offset()))
        }
        return result
    }

    @NotNull
    override fun createTraversal(@NotNull root: PsiElement): SyntaxTraverser<PsiElement> {
        return SyntaxTraverser.psiTraverser(root).filter { element ->
            element.getNode() != null && element.getNode().getElementType() === MondTypes.ARGUMENT_LIST
        }
    }

    @NotNull
    override fun getDefaultBlackList(): Set<String> = emptySet()
}
