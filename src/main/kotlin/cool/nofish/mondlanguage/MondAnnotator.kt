package cool.nofish.mondlanguage

import com.intellij.lang.annotation.AnnotationHolder
import com.intellij.lang.annotation.Annotator
import com.intellij.psi.PsiElement
import com.intellij.psi.PsiFile
import cool.nofish.mondlanguage.psi.MondTypes

class MondAnnotator : Annotator {
    override fun annotate(element: PsiElement, holder: AnnotationHolder) {
        if (element !is PsiFile) return
        for (diagnostic in MondFileAnalysis.diagnostics(element)) {
            val builder = holder.newAnnotation(diagnostic.severity(), diagnostic.message())
                .range(diagnostic.element())
            if (diagnostic.kind() == MondDiagnostics.Kind.MODULE_NOT_FOUND ||
                diagnostic.kind() == MondDiagnostics.Kind.UNRESOLVED_REQUIRE
            ) {
                builder.withFix(MondCreateModuleQuickFix(diagnostic.element(), moduleName(diagnostic.element())))
            }
            builder.create()
        }
    }

    companion object {
        private fun moduleName(element: PsiElement): String =
            if (element.getNode().getElementType() == MondTypes.MODULE_REFERENCE) {
                MondModuleIndex.moduleName(element)
            } else {
                MondModuleIndex.normalizeModuleName(element.getText())
            }
    }
}
