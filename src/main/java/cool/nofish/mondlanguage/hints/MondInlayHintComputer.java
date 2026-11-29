package cool.nofish.mondlanguage.hints;

import com.intellij.openapi.editor.Document;
import com.intellij.openapi.vfs.VirtualFile;
import com.intellij.psi.PsiDocumentManager;
import com.intellij.psi.PsiElement;
import com.intellij.psi.PsiFile;
import com.intellij.psi.PsiReference;
import com.intellij.psi.tree.IElementType;
import com.intellij.psi.util.PsiTreeUtil;
import cool.nofish.mondlanguage.MondScopeResolver;
import cool.nofish.mondlanguage.MondSymbol;
import cool.nofish.mondlanguage.MondUtil;
import cool.nofish.mondlanguage.psi.MondArgument;
import cool.nofish.mondlanguage.psi.MondArgumentList;
import cool.nofish.mondlanguage.psi.MondConstBinding;
import cool.nofish.mondlanguage.psi.MondExpression;
import cool.nofish.mondlanguage.psi.MondFunctionDeclaration;
import cool.nofish.mondlanguage.psi.MondParameter;
import cool.nofish.mondlanguage.psi.MondParameterList;
import cool.nofish.mondlanguage.psi.MondSeqDeclaration;
import cool.nofish.mondlanguage.psi.MondTypes;
import cool.nofish.mondlanguage.psi.MondUdoDeclaration;
import cool.nofish.mondlanguage.psi.MondVarBinding;
import org.jetbrains.annotations.NotNull;
import org.jetbrains.annotations.Nullable;

import java.util.ArrayList;
import java.util.List;

/**
 * Pure calculation layer for inlay hints. Kept free of UI/editor dependencies so that it can be
 * unit tested directly. Mond is dynamically typed, so no type inference is attempted: only
 * parameter names and literal value kinds are reported.
 */
public final class MondInlayHintComputer {

    /** A single hint at an absolute offset inside the file. */
    public record HintData(int offset, @NotNull String text, @NotNull String tooltip) {
    }

    private static final long MAX_FILE_SIZE = 1024L * 1024L;
    private static final int MAX_LINE_COUNT = 20_000;

    private MondInlayHintComputer() {
    }

    public static boolean isTooLarge(@Nullable PsiFile file) {
        if (file == null) {
            return true;
        }
        VirtualFile virtualFile = file.getVirtualFile();
        if (virtualFile != null && virtualFile.getLength() > MAX_FILE_SIZE) {
            return true;
        }
        Document document = PsiDocumentManager.getInstance(file.getProject()).getDocument(file);
        return document != null && document.getLineCount() > MAX_LINE_COUNT;
    }

    /**
     * Parameter name hints for every call in the file.
     */
    @NotNull
    public static List<HintData> parameterHints(@NotNull PsiFile file) {
        if (isTooLarge(file)) {
            return List.of();
        }
        List<HintData> result = new ArrayList<>();
        for (MondArgumentList list : PsiTreeUtil.findChildrenOfType(file, MondArgumentList.class)) {
            result.addAll(parameterHintsForArgumentList(list));
        }
        return result;
    }

    /**
     * Parameter name hints for a single argument list. Returns an empty list when the callee is not a
     * plain identifier, cannot be resolved, or the argument count exceeds the parameter count.
     */
    @NotNull
    public static List<HintData> parameterHintsForArgumentList(@NotNull PsiElement argumentList) {
        if (argumentList.getNode() == null
                || argumentList.getNode().getElementType() != MondTypes.ARGUMENT_LIST
                || !(argumentList instanceof MondArgumentList list)) {
            return List.of();
        }
        PsiElement lparen = PsiTreeUtil.prevVisibleLeaf(list);
        if (lparen == null || lparen.getNode() == null
                || lparen.getNode().getElementType() != MondTypes.LPAREN) {
            return List.of();
        }
        PsiElement callee = PsiTreeUtil.prevVisibleLeaf(lparen);
        if (!isSimpleIdentifier(callee)) {
            return List.of();
        }
        PsiElement beforeCallee = PsiTreeUtil.prevVisibleLeaf(callee);
        if (beforeCallee != null && beforeCallee.getNode() != null) {
            IElementType beforeType = beforeCallee.getNode().getElementType();
            if (beforeType == MondTypes.DOT || beforeType == MondTypes.RBRACKET
                    || beforeType == MondTypes.RPAREN || beforeType == MondTypes.RBRACE) {
                // Method calls and computed callees are intentionally skipped.
                return List.of();
            }
        }
        MondParameterList parameters = parameterListOfCallee(callee);
        if (parameters == null) {
            return List.of();
        }
        List<MondParameter> declared = parameters.getParameterList();
        List<MondArgument> arguments = list.getArgumentList();
        if (arguments.isEmpty() || arguments.size() > declared.size()) {
            return List.of();
        }
        List<HintData> result = new ArrayList<>();
        for (int i = 0; i < arguments.size(); i++) {
            PsiElement argument = arguments.get(i);
            String name = MondUtil.nameOf(declared.get(i));
            if (name == null || name.isEmpty()) {
                continue;
            }
            if (isSameIdentifier(argument, name) || isNamedArgument(argument)) {
                continue;
            }
            result.add(new HintData(argument.getTextRange().getStartOffset(), name + ":",
                    "Parameter '" + name + "'"));
        }
        return result;
    }

    /**
     * Literal value kind hints for `var`/`const` initializers with a single literal value.
     */
    @NotNull
    public static List<HintData> literalKindHints(@NotNull PsiFile file) {
        if (isTooLarge(file)) {
            return List.of();
        }
        List<HintData> result = new ArrayList<>();
        for (MondVarBinding binding : PsiTreeUtil.findChildrenOfType(file, MondVarBinding.class)) {
            addLiteralHint(binding.getExpression(), result);
        }
        for (MondConstBinding binding : PsiTreeUtil.findChildrenOfType(file, MondConstBinding.class)) {
            addLiteralHint(binding.getExpression(), result);
        }
        result.sort((left, right) -> Integer.compare(left.offset(), right.offset()));
        return result;
    }

    private static void addLiteralHint(@Nullable PsiElement expression, @NotNull List<HintData> result) {
        if (!(expression instanceof MondExpression)) {
            return;
        }
        String kind = literalKind(expression);
        if (kind == null) {
            return;
        }
        result.add(new HintData(expression.getTextRange().getEndOffset(), ": " + kind,
                "Literal value kind: " + kind));
    }

    private static @Nullable String literalKind(@NotNull PsiElement expression) {
        if (expression.getNode() == null) {
            return null;
        }
        var first = expression.getNode().getFirstChildNode();
        if (first == null || expression.getNode().getLastChildNode() != first) {
            return null;
        }
        IElementType type = first.getElementType();
        if (type == MondTypes.NUMBER || type == MondTypes.NAN || type == MondTypes.INFINITY) {
            return "number";
        }
        if (type == MondTypes.STRING) {
            return "string";
        }
        if (type == MondTypes.TRUE || type == MondTypes.FALSE) {
            return "bool";
        }
        if (type == MondTypes.NULL) {
            return "null";
        }
        if (type == MondTypes.UNDEFINED) {
            return "undefined";
        }
        if (type == MondTypes.ARRAY_INITIALIZER) {
            return "array";
        }
        if (type == MondTypes.OBJECT_INITIALIZER) {
            return "object";
        }
        if (type == MondTypes.FUNCTION_EXPRESSION || type == MondTypes.ARROW_EXPRESSION) {
            return "function";
        }
        if (type == MondTypes.SEQ_EXPRESSION) {
            return "seq";
        }
        return null;
    }

    private static boolean isSimpleIdentifier(@Nullable PsiElement element) {
        return element != null && element.getNode() != null
                && element.getNode().getElementType() == MondTypes.IDENTIFIER;
    }

    private static boolean isSameIdentifier(@NotNull PsiElement argument, @NotNull String name) {
        if (!name.contentEquals(argument.getText())) {
            return false;
        }
        PsiElement first = PsiTreeUtil.getDeepestFirst(argument);
        return isSimpleIdentifier(first) && first.getTextLength() == argument.getTextLength();
    }

    private static boolean isNamedArgument(@NotNull PsiElement argument) {
        PsiElement first = PsiTreeUtil.getDeepestFirst(argument);
        if (!isSimpleIdentifier(first)) {
            return false;
        }
        PsiElement next = PsiTreeUtil.nextVisibleLeaf(first);
        return next != null && next.getNode() != null
                && next.getNode().getElementType() == MondTypes.COLON;
    }

    /**
     * Resolves the callee through the language scope rules (leaf elements do not expose
     * {@link PsiElement#getReference()} in this plugin), then falls back to the reference API.
     */
    private static @Nullable MondParameterList parameterListOfCallee(@NotNull PsiElement callee) {
        String name = callee.getText();
        if (name.isEmpty()) {
            return null;
        }
        for (MondSymbol symbol : MondScopeResolver.resolve(callee, name)) {
            if (symbol.kind() != MondSymbol.Kind.FUNCTION && symbol.kind() != MondSymbol.Kind.SEQ
                    && symbol.kind() != MondSymbol.Kind.UDO) {
                continue;
            }
            MondParameterList parameters = parameterListOf(symbol.declaration());
            if (parameters != null) {
                return parameters;
            }
        }
        PsiReference reference = callee.getReference();
        PsiElement target = reference == null ? null : reference.resolve();
        return parameterListOf(target);
    }

    private static @Nullable MondParameterList parameterListOf(@Nullable PsiElement target) {
        if (target instanceof MondFunctionDeclaration function) {
            return function.getParameterList();
        }
        if (target instanceof MondSeqDeclaration seq) {
            return seq.getParameterList();
        }
        if (target instanceof MondUdoDeclaration udo) {
            return udo.getParameterList();
        }
        return null;
    }
}
