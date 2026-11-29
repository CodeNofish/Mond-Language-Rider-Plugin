package cool.nofish.mondlanguage;

import com.intellij.codeInsight.daemon.RelatedItemLineMarkerInfo;
import com.intellij.codeInsight.daemon.RelatedItemLineMarkerProvider;
import com.intellij.codeInsight.navigation.NavigationGutterIconBuilder;
import com.intellij.icons.AllIcons;
import com.intellij.psi.PsiElement;
import com.intellij.psi.PsiFile;
import com.intellij.psi.PsiReference;
import com.intellij.psi.tree.IElementType;
import com.intellij.psi.util.PsiTreeUtil;
import cool.nofish.mondlanguage.psi.MondDecorator;
import cool.nofish.mondlanguage.psi.MondDecoratorStatement;
import cool.nofish.mondlanguage.psi.MondDeclareGlobalsStatement;
import cool.nofish.mondlanguage.psi.MondModuleReference;
import cool.nofish.mondlanguage.psi.MondTypes;
import org.jetbrains.annotations.NotNull;

import java.util.ArrayList;
import java.util.Collection;
import java.util.List;

/**
 * Gutter markers for module imports, decorators, exported declarations and host injected globals.
 */
public final class MondLineMarkerProvider extends RelatedItemLineMarkerProvider {

    private static final int MAX_TARGETS = 50;

    @Override
    protected void collectNavigationMarkers(@NotNull PsiElement element,
                                            @NotNull Collection<? super RelatedItemLineMarkerInfo<?>> result) {
        IElementType type = element.getNode() == null ? null : element.getNode().getElementType();
        if (type != MondTypes.IDENTIFIER && type != MondTypes.STRING) {
            return;
        }
        collectModuleMarker(element, result);
        collectDecoratorMarker(element, result);
        collectExportMarker(element, result);
        collectGlobalMarker(element, result);
    }

    private void collectModuleMarker(@NotNull PsiElement element,
                                     @NotNull Collection<? super RelatedItemLineMarkerInfo<?>> result) {
        MondModuleReference reference = PsiTreeUtil.getParentOfType(element, MondModuleReference.class, true);
        if (reference == null) {
            return;
        }
        PsiElement statement = reference.getParent();
        if (statement == null) {
            return;
        }
        IElementType statementType = statement.getNode() == null ? null : statement.getNode().getElementType();
        if (statementType != MondTypes.IMPORT_STATEMENT
                && statementType != MondTypes.FROM_IMPORT_STATEMENT
                && statementType != MondTypes.EXPORT_STATEMENT) {
            return;
        }
        if (statementType == MondTypes.EXPORT_STATEMENT && reference.getParent() != statement) {
            return;
        }
        String name = MondModuleIndex.moduleName(reference);
        List<PsiFile> modules = limited(MondModuleIndex.resolveModule(reference, name));
        if (modules.isEmpty()) {
            return;
        }
        result.add(marker(MondIcons.FILE, "Module '" + name + "'", "Modules", modules).createLineMarkerInfo(element));
    }

    private void collectDecoratorMarker(@NotNull PsiElement element,
                                        @NotNull Collection<? super RelatedItemLineMarkerInfo<?>> result) {
        MondDecorator decorator = PsiTreeUtil.getParentOfType(element, MondDecorator.class, true);
        if (decorator == null) {
            return;
        }
        PsiElement previous = PsiTreeUtil.prevVisibleLeaf(element);
        if (previous == null || previous.getNode() == null || previous.getNode().getElementType() != MondTypes.AT) {
            return;
        }
        MondDecoratorStatement statement = PsiTreeUtil.getParentOfType(decorator, MondDecoratorStatement.class, true);
        if (statement == null) {
            return;
        }
        PsiElement target = decoratedDeclaration(statement);
        if (target == null) {
            return;
        }
        String name = MondUtil.nameOf(target);
        String tooltip = name == null ? "Decorated declaration" : "Decorated declaration '" + name + "'";
        result.add(marker(MondIcons.iconForDeclaration(target), tooltip, null, List.of(target))
                .createLineMarkerInfo(element));
    }

    private void collectExportMarker(@NotNull PsiElement element,
                                     @NotNull Collection<? super RelatedItemLineMarkerInfo<?>> result) {
        if (!MondUtil.isDeclarationName(element)) {
            return;
        }
        PsiElement declaration = element.getParent();
        if (declaration == null || !MondUtil.isTopLevelDeclaration(declaration)) {
            return;
        }
        if (!MondModuleIndex.isExportedDeclaration(declaration)) {
            return;
        }
        PsiFile file = element.getContainingFile();
        if (file == null) {
            return;
        }
        List<PsiFile> importers = limited(MondModuleIndex.importersOf(file.getOriginalFile()));
        if (importers.isEmpty()) {
            return;
        }
        String name = MondUtil.nameOf(declaration);
        result.add(marker(AllIcons.Gutter.ImplementedMethod,
                "Imported by " + importers.size() + " module(s)", "Importers", importers)
                .createLineMarkerInfo(element));
    }

    private void collectGlobalMarker(@NotNull PsiElement element,
                                     @NotNull Collection<? super RelatedItemLineMarkerInfo<?>> result) {
        PsiElement parent = element.getParent();
        boolean declaredGlobal = parent != null && parent.getNode() != null
                && parent.getNode().getElementType() == MondTypes.NAMED_BINDING
                && PsiTreeUtil.getParentOfType(parent, MondDeclareGlobalsStatement.class, true) != null;
        if (declaredGlobal) {
            String name = element.getText();
            result.add(marker(AllIcons.Nodes.Static, "Host global '" + name + "' provided by C#",
                    null, List.of()).createLineMarkerInfo(element));
            return;
        }
        if (MondUtil.isDeclarationName(element) || MondUtil.isMemberAccess(element) || MondUtil.isObjectKey(element)) {
            return;
        }
        PsiFile file = element.getContainingFile();
        if (file == null) {
            return;
        }
        List<String> provided = MondUtil.settings(element.getProject()).getProvidedGlobals();
        String name = element.getText();
        if (name.isEmpty() || !provided.contains(name)) {
            return;
        }
        PsiReference reference = element.getReference();
        if (reference != null && reference.resolve() != null) {
            return;
        }
        result.add(marker(AllIcons.Nodes.Static, "Injected global '" + name + "' provided by host", null, List.of())
                .createLineMarkerInfo(element));
    }

    private static @NotNull NavigationGutterIconBuilder<PsiElement> marker(javax.swing.Icon icon,
                                                                          @NotNull String tooltip,
                                                                          String popupTitle,
                                                                          @NotNull List<? extends PsiElement> targets) {
        NavigationGutterIconBuilder<PsiElement> builder = NavigationGutterIconBuilder.create(icon)
                .setTooltipText(tooltip)
                .setTargets(new ArrayList<>(targets));
        if (popupTitle != null && targets.size() > 1) {
            builder.setPopupTitle(popupTitle);
        }
        return builder;
    }

    private static @NotNull List<PsiFile> limited(@NotNull List<PsiFile> files) {
        return files.size() <= MAX_TARGETS ? files : files.subList(0, MAX_TARGETS);
    }

    private static PsiElement decoratedDeclaration(@NotNull MondDecoratorStatement statement) {
        if (statement.getFunctionDeclaration() != null) return statement.getFunctionDeclaration();
        if (statement.getSeqDeclaration() != null) return statement.getSeqDeclaration();
        if (statement.getUdoDeclaration() != null) return statement.getUdoDeclaration();
        if (statement.getConstDeclaration() != null) return statement.getConstDeclaration();
        return statement.getVarDeclaration();
    }
}
