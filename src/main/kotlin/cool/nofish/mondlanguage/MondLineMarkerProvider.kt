package cool.nofish.mondlanguage

import com.intellij.codeInsight.daemon.RelatedItemLineMarkerInfo
import com.intellij.codeInsight.daemon.RelatedItemLineMarkerProvider
import com.intellij.codeInsight.navigation.NavigationGutterIconBuilder
import com.intellij.icons.AllIcons
import com.intellij.psi.PsiElement
import com.intellij.psi.PsiFile
import com.intellij.psi.PsiReference
import com.intellij.psi.util.PsiTreeUtil
import cool.nofish.mondlanguage.psi.MondDecorator
import cool.nofish.mondlanguage.psi.MondDecoratorStatement
import cool.nofish.mondlanguage.psi.MondDeclareGlobalsStatement
import cool.nofish.mondlanguage.psi.MondModuleReference
import cool.nofish.mondlanguage.psi.MondTypes
import org.jetbrains.annotations.NotNull
import javax.swing.Icon

/**
 * Gutter markers for module imports, decorators, exported declarations and host injected globals.
 */
class MondLineMarkerProvider : RelatedItemLineMarkerProvider() {
    public override fun collectNavigationMarkers(
        @NotNull element: PsiElement,
        @NotNull result: MutableCollection<in RelatedItemLineMarkerInfo<*>>
    ) {
        val type = element.node?.elementType
        if (type != MondTypes.IDENTIFIER && type != MondTypes.STRING) {
            return
        }
        collectModuleMarker(element, result)
        collectDecoratorMarker(element, result)
        collectExportMarker(element, result)
        collectGlobalMarker(element, result)
    }

    private fun collectModuleMarker(
        element: PsiElement,
        result: MutableCollection<in RelatedItemLineMarkerInfo<*>>
    ) {
        val reference = PsiTreeUtil.getParentOfType(element, MondModuleReference::class.java, true) ?: return
        val statement = reference.parent ?: return
        val statementType = statement.node?.elementType
        if (statementType != MondTypes.IMPORT_STATEMENT
            && statementType != MondTypes.FROM_IMPORT_STATEMENT
            && statementType != MondTypes.EXPORT_STATEMENT
        ) {
            return
        }
        if (statementType == MondTypes.EXPORT_STATEMENT && reference.parent != statement) {
            return
        }
        val name = MondModuleIndex.moduleName(reference)
        val modules = limited(MondModuleIndex.resolveModule(reference, name))
        if (modules.isEmpty()) {
            return
        }
        result.add(
            marker(
                MondIcons.FILE,
                MondI18n.message("marker.module", name),
                MondI18n.message("marker.modules"),
                modules
            ).createLineMarkerInfo(element)
        )
    }

    private fun collectDecoratorMarker(
        element: PsiElement,
        result: MutableCollection<in RelatedItemLineMarkerInfo<*>>
    ) {
        val decorator = PsiTreeUtil.getParentOfType(element, MondDecorator::class.java, true) ?: return
        val previous = PsiTreeUtil.prevVisibleLeaf(element)
        if (previous == null || previous.node?.elementType != MondTypes.AT) {
            return
        }
        val statement = PsiTreeUtil.getParentOfType(decorator, MondDecoratorStatement::class.java, true) ?: return
        val target = decoratedDeclaration(statement) ?: return
        val name = MondUtil.nameOf(target)
        val tooltip = if (name == null) {
            MondI18n.message("marker.decorated")
        } else {
            MondI18n.message("marker.decorated.named", name)
        }
        result.add(
            marker(MondIcons.iconForDeclaration(target), tooltip, null, listOf(target))
                .createLineMarkerInfo(element)
        )
    }

    private fun collectExportMarker(
        element: PsiElement,
        result: MutableCollection<in RelatedItemLineMarkerInfo<*>>
    ) {
        if (!MondUtil.isDeclarationName(element)) {
            return
        }
        val declaration = element.parent ?: return
        if (!MondUtil.isTopLevelDeclaration(declaration)) {
            return
        }
        if (!MondModuleIndex.isExportedDeclaration(declaration)) {
            return
        }
        val file = element.containingFile ?: return
        val importers = limited(MondModuleIndex.importersOf(file.originalFile))
        if (importers.isEmpty()) {
            return
        }
        result.add(
            marker(
                AllIcons.Gutter.ImplementedMethod,
                MondI18n.message("marker.imported.by", importers.size),
                MondI18n.message("marker.importers"),
                importers
            ).createLineMarkerInfo(element)
        )
    }

    private fun collectGlobalMarker(
        element: PsiElement,
        result: MutableCollection<in RelatedItemLineMarkerInfo<*>>
    ) {
        val parent = element.parent
        val declaredGlobal = parent != null && parent.node?.elementType == MondTypes.NAMED_BINDING
            && PsiTreeUtil.getParentOfType(parent, MondDeclareGlobalsStatement::class.java, true) != null
        if (declaredGlobal) {
            val name = element.text
            result.add(
                marker(AllIcons.Nodes.Static, MondI18n.message("marker.host.global", name), null, emptyList())
                    .createLineMarkerInfo(element)
            )
            return
        }
        if (MondUtil.isDeclarationName(element) || MondUtil.isMemberAccess(element) || MondUtil.isObjectKey(element)) {
            return
        }
        if (element.containingFile == null) {
            return
        }
        val provided = MondUtil.settings(element.project).getProvidedGlobals()
        val name = element.text
        if (name.isEmpty() || !provided.contains(name)) {
            return
        }
        val reference = element.reference
        if (reference != null && reference.resolve() != null) {
            return
        }
        result.add(
            marker(AllIcons.Nodes.Static, MondI18n.message("marker.injected.global", name), null, emptyList())
                .createLineMarkerInfo(element)
        )
    }

    companion object {
        private const val MAX_TARGETS = 50

        @NotNull
        private fun marker(
            icon: Icon,
            @NotNull tooltip: String,
            popupTitle: String?,
            @NotNull targets: List<out PsiElement>
        ): NavigationGutterIconBuilder<PsiElement> {
            val builder = NavigationGutterIconBuilder.create(icon)
                .setTooltipText(tooltip)
                .setTargets(ArrayList(targets))
            if (popupTitle != null && targets.size > 1) {
                builder.setPopupTitle(popupTitle)
            }
            return builder
        }

        private fun limited(files: List<PsiFile>): List<PsiFile> =
            if (files.size <= MAX_TARGETS) files else files.subList(0, MAX_TARGETS)

        private fun decoratedDeclaration(statement: MondDecoratorStatement): PsiElement? {
            statement.functionDeclaration?.let { return it }
            statement.seqDeclaration?.let { return it }
            statement.udoDeclaration?.let { return it }
            statement.constDeclaration?.let { return it }
            return statement.varDeclaration
        }
    }
}
