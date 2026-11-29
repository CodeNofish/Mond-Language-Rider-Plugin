package cool.nofish.mondlanguage;

import com.intellij.lang.annotation.AnnotationHolder;
import com.intellij.lang.annotation.Annotator;
import com.intellij.psi.PsiElement;
import com.intellij.psi.PsiFile;
import cool.nofish.mondlanguage.MondDiagnostics.Diagnostic;
import cool.nofish.mondlanguage.psi.MondTypes;
import org.jetbrains.annotations.NotNull;

public class MondAnnotator implements Annotator {
    @Override
    public void annotate(@NotNull PsiElement element, @NotNull AnnotationHolder holder) {
        if (!(element instanceof PsiFile file)) return;
        for (Diagnostic diagnostic : MondFileAnalysis.diagnostics(file)) {
            var builder = holder.newAnnotation(diagnostic.severity(), diagnostic.message())
                    .range(diagnostic.element());
            if (diagnostic.kind() == MondDiagnostics.Kind.MODULE_NOT_FOUND
                    || diagnostic.kind() == MondDiagnostics.Kind.UNRESOLVED_REQUIRE) {
                builder.withFix(new MondCreateModuleQuickFix(diagnostic.element(), moduleName(diagnostic.element())));
            }
            builder.create();
        }
    }

    @NotNull
    private static String moduleName(@NotNull PsiElement element) {
        return element.getNode().getElementType() == MondTypes.MODULE_REFERENCE
                ? MondModuleIndex.moduleName(element)
                : MondModuleIndex.normalizeModuleName(element.getText());
    }
}
