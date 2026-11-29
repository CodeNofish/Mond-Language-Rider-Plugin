package cool.nofish.mondlanguage.intentions;

import com.intellij.codeInsight.intention.impl.BaseIntentionAction;
import com.intellij.openapi.command.WriteCommandAction;
import com.intellij.openapi.editor.Document;
import com.intellij.openapi.editor.Editor;
import com.intellij.openapi.project.Project;
import com.intellij.openapi.util.TextRange;
import com.intellij.psi.PsiDocumentManager;
import com.intellij.psi.PsiElement;
import com.intellij.psi.PsiFile;
import com.intellij.psi.tree.IElementType;
import com.intellij.psi.util.PsiTreeUtil;
import cool.nofish.mondlanguage.MondScopeResolver;
import cool.nofish.mondlanguage.MondSymbol;
import cool.nofish.mondlanguage.MondUtil;
import cool.nofish.mondlanguage.psi.MondBlock;
import cool.nofish.mondlanguage.psi.MondTypes;
import org.jetbrains.annotations.NotNull;
import org.jetbrains.annotations.Nullable;

import java.util.ArrayList;
import java.util.LinkedHashSet;
import java.util.List;
import java.util.Set;

/**
 * Extracts the selected statements into a new top level function and replaces the selection
 * with a call. Free variables become parameters; anything the intention cannot handle safely
 * makes it unavailable instead of producing broken code.
 */
public final class MondExtractFunctionIntention extends BaseIntentionAction {

    private static final Set<IElementType> FLOW_CONTROL = Set.of(
            MondTypes.RETURN, MondTypes.YIELD, MondTypes.BREAK, MondTypes.CONTINUE
    );

    private static final int MAX_PARAMETERS = 6;

    @Override
    public @NotNull String getText() {
        return "Extract function";
    }

    @Override
    public @NotNull String getFamilyName() {
        return "Extract Mond function";
    }

    @Override
    public boolean isAvailable(@NotNull Project project, @Nullable Editor editor, @Nullable PsiFile file) {
        return plan(editor, file) != null;
    }

    @Override
    public void invoke(@NotNull Project project, @Nullable Editor editor, @NotNull PsiFile file) {
        Plan plan = plan(editor, file);
        if (plan == null || editor == null) {
            return;
        }
        Document document = editor.getDocument();
        String call = plan.functionName + "(" + String.join(", ", plan.parameters) + ");";
        String functionText = functionText(plan, document.getText(plan.range));
        WriteCommandAction.runWriteCommandAction(project, getText(), null, () -> {
            document.replaceString(plan.range.getStartOffset(), plan.range.getEndOffset(), call);
            int anchor = plan.anchorEnd + call.length() - plan.range.getLength();
            document.insertString(anchor, "\n\n" + functionText);
            PsiDocumentManager.getInstance(project).commitDocument(document);
        }, file);
    }

    private static @NotNull String functionText(@NotNull Plan plan, @NotNull String body) {
        StringBuilder builder = new StringBuilder();
        builder.append("fun ").append(plan.functionName).append('(')
                .append(String.join(", ", plan.parameters)).append(") {\n");
        for (String line : dedent(body).split("\n", -1)) {
            if (line.isBlank()) {
                builder.append('\n');
            } else {
                builder.append("    ").append(line).append('\n');
            }
        }
        builder.append('}');
        return builder.toString();
    }

    private static @NotNull String dedent(@NotNull String body) {
        String[] lines = body.split("\n", -1);
        int indent = Integer.MAX_VALUE;
        for (String line : lines) {
            if (line.isBlank()) {
                continue;
            }
            int current = 0;
            while (current < line.length() && line.charAt(current) == ' ') {
                current++;
            }
            indent = Math.min(indent, current);
        }
        if (indent == Integer.MAX_VALUE || indent == 0) {
            return body;
        }
        StringBuilder result = new StringBuilder();
        for (int i = 0; i < lines.length; i++) {
            String line = lines[i];
            result.append(line.length() >= indent ? line.substring(indent) : line.stripLeading());
            if (i < lines.length - 1) {
                result.append('\n');
            }
        }
        return result.toString();
    }

    private static @Nullable Plan plan(@Nullable Editor editor, @Nullable PsiFile file) {
        if (editor == null || file == null || !editor.getSelectionModel().hasSelection()) {
            return null;
        }
        int start = editor.getSelectionModel().getSelectionStart();
        int end = editor.getSelectionModel().getSelectionEnd();
        if (start >= end) {
            return null;
        }
        TextRange range = TextRange.create(start, end);
        PsiElement startElement = file.findElementAt(start);
        PsiElement endElement = file.findElementAt(Math.max(start, end - 1));
        if (startElement == null || endElement == null) {
            return null;
        }
        MondBlock block = PsiTreeUtil.getParentOfType(startElement, MondBlock.class, false);
        if (block == null || PsiTreeUtil.getParentOfType(endElement, MondBlock.class, false) != block) {
            return null;
        }
        List<PsiElement> statements = new ArrayList<>();
        for (PsiElement child : block.getChildren()) {
            if (child.getNode() == null || child.getNode().getElementType() != MondTypes.STATEMENT
                    || child.getTextRange() == null || !overlaps(child.getTextRange(), range)) {
                continue;
            }
            if (!range.contains(child.getTextRange())) {
                return null;
            }
            statements.add(child);
        }
        if (statements.isEmpty()) {
            return null;
        }
        TextRange selection = TextRange.create(statements.get(0).getTextRange().getStartOffset(),
                statements.get(statements.size() - 1).getTextRange().getEndOffset());
        if (containsFlowControl(block, selection)) {
            return null;
        }
        List<String> parameters = freeVariables(block, selection);
        if (parameters.size() > MAX_PARAMETERS) {
            return null;
        }
        PsiElement anchor = topLevelStatement(block);
        if (anchor == null || anchor.getTextRange() == null) {
            return null;
        }
        return new Plan(selection, uniqueName(block, "extracted"), parameters, anchor.getTextRange().getEndOffset());
    }

    private static boolean containsFlowControl(@NotNull MondBlock block, @NotNull TextRange range) {
        for (PsiElement element : PsiTreeUtil.findChildrenOfType(block, PsiElement.class)) {
            if (element.getTextRange() == null || !range.contains(element.getTextRange())) {
                continue;
            }
            if (element.getFirstChild() != null) {
                continue;
            }
            if (FLOW_CONTROL.contains(element.getNode().getElementType())) {
                return true;
            }
        }
        return false;
    }

    private static @NotNull List<String> freeVariables(@NotNull MondBlock block, @NotNull TextRange range) {
        Set<String> result = new LinkedHashSet<>();
        for (PsiElement element : PsiTreeUtil.findChildrenOfType(block, PsiElement.class)) {
            if (element.getTextRange() == null || !range.contains(element.getTextRange())) {
                continue;
            }
            if (element.getFirstChild() != null || element.getNode().getElementType() != MondTypes.IDENTIFIER) {
                continue;
            }
            String name = element.getText();
            if (name.isEmpty() || MondUtil.isDeclarationName(element)
                    || MondUtil.isMemberAccess(element) || MondUtil.isObjectKey(element)
                    || MondUtil.isModuleName(element)) {
                continue;
            }
            List<MondSymbol> symbols = MondScopeResolver.resolve(element, name).stream()
                    .filter(symbol -> symbol.kind() != MondSymbol.Kind.BUILTIN && symbol.declaration() != null)
                    .toList();
            if (symbols.isEmpty()) {
                continue;
            }
            boolean local = symbols.stream().anyMatch(symbol -> symbol.declaration().getTextRange() != null
                    && range.contains(symbol.declaration().getTextRange()));
            if (!local) {
                result.add(name);
            }
        }
        return List.copyOf(result);
    }

    private static @NotNull String uniqueName(@NotNull PsiElement context, @NotNull String base) {
        String candidate = base;
        int index = 1;
        while (!MondScopeResolver.resolve(context, candidate).isEmpty()) {
            candidate = base + index;
            index++;
        }
        return candidate;
    }

    private static @Nullable PsiElement topLevelStatement(@NotNull PsiElement element) {
        PsiElement current = element;
        while (current != null && current.getNode() != null) {
            PsiElement parent = current.getParent();
            if (parent instanceof PsiFile) {
                return current;
            }
            current = parent;
        }
        return null;
    }

    private static boolean overlaps(@NotNull TextRange candidate, @NotNull TextRange range) {
        return candidate.getStartOffset() < range.getEndOffset() && range.getStartOffset() < candidate.getEndOffset();
    }

    private record Plan(@NotNull TextRange range, @NotNull String functionName,
                        @NotNull List<String> parameters, int anchorEnd) {
    }
}
