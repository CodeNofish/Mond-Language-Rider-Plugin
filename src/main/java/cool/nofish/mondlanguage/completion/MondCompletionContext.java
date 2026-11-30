package cool.nofish.mondlanguage.completion;

import com.intellij.psi.PsiElement;
import com.intellij.psi.tree.IElementType;
import com.intellij.psi.util.PsiTreeUtil;
import cool.nofish.mondlanguage.MondModuleIndex;
import cool.nofish.mondlanguage.psi.MondArgumentList;
import cool.nofish.mondlanguage.psi.MondDecorator;
import cool.nofish.mondlanguage.psi.MondFunctionBody;
import cool.nofish.mondlanguage.psi.MondImportBindings;
import cool.nofish.mondlanguage.psi.MondObjectEntry;
import cool.nofish.mondlanguage.psi.MondObjectInitializer;
import cool.nofish.mondlanguage.psi.MondParameterList;
import cool.nofish.mondlanguage.psi.MondTypes;
import org.jetbrains.annotations.NotNull;
import org.jetbrains.annotations.Nullable;

/**
 * Single entry point for "what kind of completion does this caret position want".
 *
 * <p>Before this existed the contributor chained a few scattered boolean checks and forgot to stop after
 * member completion, so {@code obj.} also offered keywords. All position analysis now goes through
 * {@link #detect(PsiElement)} and the contributor only dispatches on the result.
 */
public final class MondCompletionContext {
    public enum Kind {
        /** Comment or plain string literal: no completion at all. */
        NONE,
        /** {@code import <caret>} / {@code from <caret> import ...}: module names only. */
        MODULE_REFERENCE,
        /** Inside {@code import { ... }}: exported symbols of the referenced module only. */
        IMPORT_BINDING,
        /** After {@code obj.}: members only. */
        MEMBER,
        /** After {@code @}: resolvable decorator functions only. */
        DECORATOR,
        /** Object initializer key or a string index: meta methods plus surrounding keys. */
        OBJECT_KEY,
        /** Inside a call argument list: callable symbols, constants and scoped variables. */
        CALL_ARGUMENT,
        /** Statement / expression position: the full keyword and symbol set. */
        GENERAL
    }

    private MondCompletionContext() {
    }

    @NotNull
    public static Kind detect(@Nullable PsiElement position) {
        if (position == null || position.getNode() == null) return Kind.GENERAL;
        if (isComment(position)) return Kind.NONE;

        PsiElement parent = position.getParent();
        if (parent != null && parent.getNode() != null
                && parent.getNode().getElementType() == MondTypes.MODULE_REFERENCE) {
            return Kind.MODULE_REFERENCE;
        }
        if (PsiTreeUtil.getParentOfType(position, MondImportBindings.class) != null) return Kind.IMPORT_BINDING;
        if (isMemberAccess(position)) return Kind.MEMBER;
        if (isObjectKey(position)) return Kind.OBJECT_KEY;
        if (isDecoratorName(position)) return Kind.DECORATOR;
        if (isStringIndex(position)) return Kind.OBJECT_KEY;
        if (isStringLiteral(position)) return Kind.NONE;
        if (PsiTreeUtil.getParentOfType(position, MondArgumentList.class) != null) return Kind.CALL_ARGUMENT;
        return Kind.GENERAL;
    }

    /**
     * Qualifier leaf of a member access, i.e. {@code obj} for {@code obj.<caret>}. Returns {@code null}
     * when the caret does not follow a dot.
     */
    @Nullable
    public static PsiElement qualifierLeaf(@Nullable PsiElement position) {
        if (position == null) return null;
        PsiElement dot = PsiTreeUtil.prevVisibleLeaf(position);
        if (dot == null || dot.getNode() == null || dot.getNode().getElementType() != MondTypes.DOT) return null;
        return PsiTreeUtil.prevVisibleLeaf(dot);
    }

    /**
     * Qualifier text without quotes, e.g. {@code Json} for {@code Json.<caret>}. Only identifiers and string
     * literals are returned; arbitrary expressions such as {@code foo().<caret>} yield {@code null}.
     */
    @Nullable
    public static String qualifierText(@Nullable PsiElement position) {
        PsiElement qualifier = qualifierLeaf(position);
        if (qualifier == null || qualifier.getNode() == null) return null;
        var type = qualifier.getNode().getElementType();
        if (type == MondTypes.IDENTIFIER || type == MondTypes.STRING) {
            return MondModuleIndex.normalizeModuleName(qualifier.getText());
        }
        return null;
    }

    /** True when the caret is inside a quoted key of an index expression, e.g. {@code obj["__a<caret>"]}. */
    public static boolean isStringIndex(@Nullable PsiElement position) {
        if (position == null) return false;
        PsiElement prev = PsiTreeUtil.prevVisibleLeaf(position);
        if (prev == null || prev.getNode() == null) return false;
        IElementType prevType = prev.getNode().getElementType();
        PsiElement bracket = prevType == MondTypes.STRING ? PsiTreeUtil.prevVisibleLeaf(prev)
                : prevType == MondTypes.LBRACKET ? prev : null;
        if (bracket == null || bracket.getNode() == null
                || bracket.getNode().getElementType() != MondTypes.LBRACKET) {
            return false;
        }
        PsiElement qualifier = PsiTreeUtil.prevVisibleLeaf(bracket);
        if (qualifier == null || qualifier.getNode() == null) return false;
        var type = qualifier.getNode().getElementType();
        return type == MondTypes.IDENTIFIER || type == MondTypes.STRING
                || type == MondTypes.RPAREN || type == MondTypes.RBRACKET;
    }

    /** The caret leaf itself may be the comment token, so both the leaf and its predecessor are checked. */
    private static boolean isComment(@NotNull PsiElement position) {
        if (isCommentToken(position)) return true;
        PsiElement prev = PsiTreeUtil.prevVisibleLeaf(position);
        return prev != null && isCommentToken(prev);
    }

    private static boolean isCommentToken(@NotNull PsiElement element) {
        if (element.getNode() == null) return false;
        var type = element.getNode().getElementType();
        return type == MondTypes.LINE_COMMENT || type == MondTypes.BLOCK_COMMENT;
    }

    private static boolean isMemberAccess(@NotNull PsiElement position) {
        PsiElement prev = PsiTreeUtil.prevVisibleLeaf(position);
        return prev != null && prev.getNode() != null
                && prev.getNode().getElementType() == MondTypes.DOT;
    }

    private static boolean isStringLiteral(@NotNull PsiElement position) {
        if (position.getNode() != null && position.getNode().getElementType() == MondTypes.STRING) return true;
        PsiElement prev = PsiTreeUtil.prevVisibleLeaf(position);
        return prev != null && prev.getNode() != null
                && prev.getNode().getElementType() == MondTypes.STRING;
    }

    /**
     * Key position of an object initializer. A colon before the caret means the caret sits in the value part,
     * and parameter lists / function bodies inside an entry are not keys either.
     */
    private static boolean isObjectKey(@NotNull PsiElement position) {
        if (PsiTreeUtil.getParentOfType(position, MondParameterList.class) != null
                || PsiTreeUtil.getParentOfType(position, MondFunctionBody.class) != null) {
            return false;
        }
        MondObjectEntry entry = PsiTreeUtil.getParentOfType(position, MondObjectEntry.class);
        if (entry == null) {
            return PsiTreeUtil.getParentOfType(position, MondObjectInitializer.class) != null;
        }
        int caret = position.getTextRange() == null ? -1 : position.getTextRange().getStartOffset();
        int entryStart = entry.getTextRange() == null ? -1 : entry.getTextRange().getStartOffset();
        if (caret < 0 || entryStart < 0) return false;
        for (PsiElement leaf = entry.getFirstChild(); leaf != null; leaf = PsiTreeUtil.nextVisibleLeaf(leaf)) {
            if (leaf.getTextRange() == null || leaf.getTextRange().getStartOffset() >= caret) break;
            if (leaf.getNode() != null && leaf.getNode().getElementType() == MondTypes.COLON) return false;
        }
        return true;
    }

    /**
     * Names the expression right after {@code @}. Arguments of a decorator call are excluded by tracking
     * the parenthesis depth between the {@code @} token and the caret.
     */
    private static boolean isDecoratorName(@NotNull PsiElement position) {
        MondDecorator decorator = PsiTreeUtil.getParentOfType(position, MondDecorator.class);
        if (decorator == null) return false;
        int caret = position.getTextRange() == null ? -1 : position.getTextRange().getStartOffset();
        if (caret < 0) return false;
        int depth = 0;
        for (PsiElement leaf = decorator.getFirstChild(); leaf != null; leaf = PsiTreeUtil.nextVisibleLeaf(leaf)) {
            if (leaf.getTextRange() == null || leaf.getTextRange().getStartOffset() >= caret) break;
            if (leaf.getNode() == null) continue;
            var type = leaf.getNode().getElementType();
            if (type == MondTypes.LPAREN) depth++;
            else if (type == MondTypes.RPAREN) depth--;
        }
        return depth == 0;
    }
}
