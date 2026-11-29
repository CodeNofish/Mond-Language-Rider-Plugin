package cool.nofish.mondlanguage.hints;

import com.intellij.codeInsight.hints.InlayInfo;
import com.intellij.codeInsight.hints.InlayParameterHintsProvider;
import com.intellij.psi.PsiElement;
import com.intellij.psi.PsiFile;
import com.intellij.psi.SyntaxTraverser;
import cool.nofish.mondlanguage.psi.MondTypes;
import org.jetbrains.annotations.NotNull;

import java.util.ArrayList;
import java.util.List;
import java.util.Set;

/**
 * Parameter name hints shown in front of call arguments. Shares the calculation logic with
 * {@link MondInlayHintComputer} so that both inlay flavors stay consistent.
 */
public final class MondParameterHintsProvider implements InlayParameterHintsProvider {

    @Override
    public @NotNull List<InlayInfo> getParameterHints(@NotNull PsiElement element) {
        PsiFile file = element.getContainingFile();
        if (file == null || MondInlayHintComputer.isTooLarge(file)) {
            return List.of();
        }
        List<MondInlayHintComputer.HintData> hints =
                MondInlayHintComputer.parameterHintsForArgumentList(element);
        if (hints.isEmpty()) {
            return List.of();
        }
        List<InlayInfo> result = new ArrayList<>(hints.size());
        for (MondInlayHintComputer.HintData hint : hints) {
            result.add(new InlayInfo(hint.text(), hint.offset()));
        }
        return result;
    }

    @Override
    public @NotNull SyntaxTraverser<PsiElement> createTraversal(@NotNull PsiElement root) {
        return SyntaxTraverser.psiTraverser(root).filter(element -> element.getNode() != null
                && element.getNode().getElementType() == MondTypes.ARGUMENT_LIST);
    }

    @Override
    public @NotNull Set<String> getDefaultBlackList() {
        return Set.of();
    }

    @Override
    public @NotNull String getSettingsPreview() {
        return "fun move(point, distance) -> point;\nvar next = move(origin, 2);\n";
    }
}
