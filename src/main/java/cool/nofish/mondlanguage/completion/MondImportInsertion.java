package cool.nofish.mondlanguage.completion;

import com.intellij.openapi.command.WriteCommandAction;
import com.intellij.openapi.editor.Document;
import com.intellij.openapi.editor.Editor;
import com.intellij.openapi.project.Project;
import com.intellij.psi.PsiDocumentManager;
import com.intellij.psi.PsiElement;
import com.intellij.psi.PsiFile;
import com.intellij.psi.codeStyle.CodeStyleManager;
import com.intellij.psi.util.PsiTreeUtil;
import cool.nofish.mondlanguage.MondModuleIndex;
import cool.nofish.mondlanguage.psi.MondDestructField;
import cool.nofish.mondlanguage.psi.MondFromImportStatement;
import cool.nofish.mondlanguage.psi.MondImportBindings;
import cool.nofish.mondlanguage.psi.MondImportStatement;
import cool.nofish.mondlanguage.psi.MondModuleReference;
import cool.nofish.mondlanguage.psi.MondNamedBinding;
import org.jetbrains.annotations.NotNull;
import org.jetbrains.annotations.Nullable;

import java.util.HashSet;
import java.util.Set;

/**
 * Document level import insertion, kept free of completion plumbing so it can be unit tested directly.
 *
 * <p>Existing {@code from X import { ... }} statements are extended in place, otherwise the new statement is
 * written after the last import. Repeating the same insertion is a no-op.
 */
public final class MondImportInsertion {
    private MondImportInsertion() {
    }

    public static void insert(@NotNull PsiFile file, @NotNull String symbol, @NotNull String moduleReference,
                              @Nullable Editor editor) {
        Project project = file.getProject();
        Document document = PsiDocumentManager.getInstance(project).getDocument(file);
        String reference = moduleReference.trim();
        if (document == null || reference.isEmpty()) return;

        WriteCommandAction.runWriteCommandAction(project, () -> {
            MondFromImportStatement existing = findFromImport(file, reference);
            if (existing != null) {
                if (hasBinding(existing, symbol)) return;
                String replacement = mergeBinding(existing.getText(), symbol);
                if (replacement == null) return;
                document.replaceString(existing.getTextRange().getStartOffset(),
                        existing.getTextRange().getEndOffset(), replacement);
            } else {
                int offset = insertionOffset(file);
                String statement = "from " + reference + " import { " + symbol + " };";
                boolean emptyFile = file.getTextLength() == 0;
                String text = offset == 0
                        ? statement + "\n" + (emptyFile ? "" : "\n")
                        : "\n" + statement + "\n";
                document.insertString(offset, text);
                if (editor != null) {
                    editor.getCaretModel().moveToOffset(offset + ("\n" + statement).length());
                }
            }
            PsiDocumentManager.getInstance(project).commitDocument(document);
            CodeStyleManager.getInstance(project).reformat(file);
        });
    }

    @Nullable
    private static MondFromImportStatement findFromImport(@NotNull PsiFile file, @NotNull String reference) {
        Set<String> targets = new HashSet<>();
        for (PsiFile module : MondModuleIndex.resolveModule(file, reference)) {
            if (module.getVirtualFile() != null) targets.add(module.getVirtualFile().getPath());
        }
        String normalized = MondModuleIndex.normalizeModuleName(reference);
        for (MondFromImportStatement statement : PsiTreeUtil.findChildrenOfType(file,
                MondFromImportStatement.class)) {
            MondModuleReference moduleReference = PsiTreeUtil.findChildOfType(statement, MondModuleReference.class);
            if (moduleReference == null) continue;
            if (MondModuleIndex.moduleName(moduleReference).equals(normalized)) return statement;
            if (targets.isEmpty()) continue;
            for (PsiFile module : MondModuleIndex.resolveModule(file,
                    MondModuleIndex.moduleName(moduleReference))) {
                if (module.getVirtualFile() != null && targets.contains(module.getVirtualFile().getPath())) {
                    return statement;
                }
            }
        }
        return null;
    }

    private static boolean hasBinding(@NotNull MondFromImportStatement statement, @NotNull String symbol) {
        MondImportBindings bindings = PsiTreeUtil.findChildOfType(statement, MondImportBindings.class);
        if (bindings == null) return false;
        for (MondDestructField field : bindings.getDestructFieldList()) {
            for (MondNamedBinding binding : field.getNamedBindingList()) {
                if (symbol.equals(binding.getName())) return true;
            }
        }
        return false;
    }

    @Nullable
    private static String mergeBinding(@NotNull String statementText, @NotNull String symbol) {
        int brace = statementText.lastIndexOf('}');
        if (brace < 0) return null;
        String before = statementText.substring(0, brace).stripTrailing();
        String separator = before.endsWith("{") ? " " : ", ";
        return before + separator + symbol + " " + statementText.substring(brace);
    }

    private static int insertionOffset(@NotNull PsiFile file) {
        int offset = 0;
        for (MondImportStatement statement : PsiTreeUtil.findChildrenOfType(file, MondImportStatement.class)) {
            offset = Math.max(offset, endOffset(statement));
        }
        for (MondFromImportStatement statement : PsiTreeUtil.findChildrenOfType(file,
                MondFromImportStatement.class)) {
            offset = Math.max(offset, endOffset(statement));
        }
        return offset;
    }

    private static int endOffset(@NotNull PsiElement element) {
        return element.getTextRange() == null ? 0 : element.getTextRange().getEndOffset();
    }
}
