package cool.nofish.mondlanguage.highlighting;

import com.intellij.lang.annotation.AnnotationHolder;
import com.intellij.lang.annotation.Annotator;
import com.intellij.lang.annotation.HighlightSeverity;
import com.intellij.openapi.editor.colors.TextAttributesKey;
import com.intellij.psi.PsiElement;
import cool.nofish.mondlanguage.MondSyntaxHighlighter;
import org.jetbrains.annotations.NotNull;

/**
 * Applies semantic colors as silent information annotations; it never reports problems.
 */
public final class MondSemanticAnnotator implements Annotator {

    @Override
    public void annotate(@NotNull PsiElement element, @NotNull AnnotationHolder holder) {
        TextAttributesKey key = keyFor(MondSemanticRoles.roleOf(element));
        if (key == null) {
            return;
        }
        holder.newSilentAnnotation(HighlightSeverity.INFORMATION)
                .range(element)
                .textAttributes(key)
                .create();
    }

    public static TextAttributesKey keyFor(@NotNull MondSemanticRoles.Role role) {
        return switch (role) {
            case LOCAL_VARIABLE -> MondSyntaxHighlighter.LOCAL_VARIABLE;
            case PARAMETER -> MondSyntaxHighlighter.PARAMETER;
            case IMPORT_BINDING -> MondSyntaxHighlighter.IMPORT_BINDING;
            case CONST_DECLARATION -> MondSyntaxHighlighter.CONST_DECLARATION;
            case BUILTIN -> MondSyntaxHighlighter.BUILTIN;
            case DECORATOR -> MondSyntaxHighlighter.DECORATOR;
            case HOST_GLOBAL -> MondSyntaxHighlighter.HOST_GLOBAL;
            case NONE -> null;
        };
    }
}
