package cool.nofish.mondlanguage.highlighting

import com.intellij.lang.annotation.AnnotationHolder
import com.intellij.lang.annotation.Annotator
import com.intellij.lang.annotation.HighlightSeverity
import com.intellij.openapi.editor.colors.TextAttributesKey
import com.intellij.psi.PsiElement
import cool.nofish.mondlanguage.MondSyntaxHighlighter
import cool.nofish.mondlanguage.highlighting.MondSemanticRoles.Role

/**
 * Applies semantic colors as silent information annotations; it never reports problems.
 */
class MondSemanticAnnotator : Annotator {
    override fun annotate(element: PsiElement, holder: AnnotationHolder) {
        val key = keyFor(MondSemanticRoles.roleOf(element)) ?: return
        holder.newSilentAnnotation(HighlightSeverity.INFORMATION)
            .range(element)
            .textAttributes(key)
            .create()
    }

    companion object {
        @JvmStatic
        fun keyFor(role: Role): TextAttributesKey? = when (role) {
            Role.LOCAL_VARIABLE -> MondSyntaxHighlighter.LOCAL_VARIABLE
            Role.PARAMETER -> MondSyntaxHighlighter.PARAMETER
            Role.IMPORT_BINDING -> MondSyntaxHighlighter.IMPORT_BINDING
            Role.CONST_DECLARATION -> MondSyntaxHighlighter.CONST_DECLARATION
            Role.BUILTIN -> MondSyntaxHighlighter.BUILTIN
            Role.DECORATOR -> MondSyntaxHighlighter.DECORATOR
            Role.HOST_GLOBAL -> MondSyntaxHighlighter.HOST_GLOBAL
            Role.NONE -> null
        }
    }
}
