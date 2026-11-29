package cool.nofish.mondlanguage;

import com.intellij.lang.cacheBuilder.DefaultWordsScanner;
import com.intellij.lang.cacheBuilder.WordsScanner;
import com.intellij.lang.findUsages.FindUsagesProvider;
import com.intellij.psi.PsiElement;
import cool.nofish.mondlanguage.psi.MondTypes;
import org.jetbrains.annotations.NotNull;
import org.jetbrains.annotations.Nullable;

public class MondFindUsagesProvider implements FindUsagesProvider {
    @Nullable
    @Override
    public WordsScanner getWordsScanner() {
        return new DefaultWordsScanner(new MondLexerAdapter(),
                MondTokenSets.IDENTIFIERS, MondTokenSets.COMMENTS, MondTokenSets.STRINGS);
    }

    @Override
    public boolean canFindUsagesFor(@NotNull PsiElement psiElement) {
        return MondUtil.isDeclaration(psiElement);
    }

    @Nullable
    @Override
    public String getHelpId(@NotNull PsiElement psiElement) {
        return null;
    }

    @NotNull
    @Override
    public String getType(@NotNull PsiElement element) {
        if (element.getNode().getElementType() == MondTypes.FUNCTION_DECLARATION) return "function";
        if (element.getNode().getElementType() == MondTypes.SEQ_DECLARATION) return "sequence";
        if (element.getNode().getElementType() == MondTypes.CONST_BINDING) return "constant";
        if (element.getNode().getElementType() == MondTypes.PARAMETER) return "parameter";
        if (element.getNode().getElementType() == MondTypes.NAMED_BINDING) return "variable";
        if (element.getNode().getElementType() == MondTypes.UDO_DECLARATION) return "operator";
        return "variable";
    }

    @NotNull
    @Override
    public String getDescriptiveName(@NotNull PsiElement element) {
        String name = MondUtil.nameOf(element);
        return name == null ? "<anonymous>" : name;
    }

    @NotNull
    @Override
    public String getNodeText(@NotNull PsiElement element, boolean useFullName) {
        return getDescriptiveName(element);
    }
}
