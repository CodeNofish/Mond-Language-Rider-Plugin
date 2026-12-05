package cool.nofish.mondlanguage.completion

import com.intellij.psi.PsiElement
import com.intellij.psi.util.PsiTreeUtil
import cool.nofish.mondlanguage.MondModuleIndex
import cool.nofish.mondlanguage.psi.MondArgumentList
import cool.nofish.mondlanguage.psi.MondDecorator
import cool.nofish.mondlanguage.psi.MondFunctionBody
import cool.nofish.mondlanguage.psi.MondImportBindings
import cool.nofish.mondlanguage.psi.MondObjectEntry
import cool.nofish.mondlanguage.psi.MondObjectInitializer
import cool.nofish.mondlanguage.psi.MondParameterList
import cool.nofish.mondlanguage.psi.MondTypes

/**
 * Single entry point for "what kind of completion does this caret position want".
 *
 * <p>Before this existed the contributor chained a few scattered boolean checks and forgot to stop after
 * member completion, so {@code obj.} also offered keywords. All position analysis now goes through
 * [detect] and the contributor only dispatches on the result.
 */
object MondCompletionContext {
    enum class Kind {
        /** Comment or plain string literal: no completion at all. */
        NONE,
        /** `import <caret>` / `from <caret> import ...`: module names only. */
        MODULE_REFERENCE,
        /** Inside `import { ... }}`: exported symbols of the referenced module only. */
        IMPORT_BINDING,
        /** After `obj.`: members only. */
        MEMBER,
        /** After `@`: resolvable decorator functions only. */
        DECORATOR,
        /** Object initializer key or a string index: meta methods plus surrounding keys. */
        OBJECT_KEY,
        /** Inside a call argument list: callable symbols, constants and scoped variables. */
        CALL_ARGUMENT,
        /** Statement / expression position: the full keyword and symbol set. */
        GENERAL
    }

    @JvmStatic
    fun detect(position: PsiElement?): Kind {
        if (position == null || position.node == null) return Kind.GENERAL
        if (isComment(position)) return Kind.NONE

        val parent = position.parent
        if (parent != null && parent.node?.elementType == MondTypes.MODULE_REFERENCE) {
            return Kind.MODULE_REFERENCE
        }
        if (PsiTreeUtil.getParentOfType(position, MondImportBindings::class.java) != null) return Kind.IMPORT_BINDING
        if (isMemberAccess(position)) return Kind.MEMBER
        if (isObjectKey(position)) return Kind.OBJECT_KEY
        if (isDecoratorName(position)) return Kind.DECORATOR
        if (isStringIndex(position)) return Kind.OBJECT_KEY
        if (isStringLiteral(position)) return Kind.NONE
        if (PsiTreeUtil.getParentOfType(position, MondArgumentList::class.java) != null) return Kind.CALL_ARGUMENT
        return Kind.GENERAL
    }

    /**
     * Qualifier leaf of a member access, i.e. `obj` for `obj.<caret>`. Returns `null`
     * when the caret does not follow a dot.
     */
    @JvmStatic
    fun qualifierLeaf(position: PsiElement?): PsiElement? {
        if (position == null) return null
        val dot = PsiTreeUtil.prevVisibleLeaf(position) ?: return null
        if (dot.node?.elementType != MondTypes.DOT) return null
        return PsiTreeUtil.prevVisibleLeaf(dot)
    }

    /**
     * Qualifier text without quotes, e.g. `Json` for `Json.<caret>`. Only identifiers and string
     * literals are returned; arbitrary expressions such as `foo().<caret>` yield `null`.
     */
    @JvmStatic
    fun qualifierText(position: PsiElement?): String? {
        val qualifier = qualifierLeaf(position) ?: return null
        val type = qualifier.node?.elementType ?: return null
        if (type == MondTypes.IDENTIFIER || type == MondTypes.STRING) {
            return MondModuleIndex.normalizeModuleName(qualifier.text)
        }
        return null
    }

    /** True when the caret is inside a quoted key of an index expression, e.g. `obj["__a<caret>"]`. */
    @JvmStatic
    fun isStringIndex(position: PsiElement?): Boolean {
        if (position == null) return false
        val prev = PsiTreeUtil.prevVisibleLeaf(position) ?: return false
        val prevType = prev.node?.elementType ?: return false
        val bracket = if (prevType == MondTypes.STRING) {
            PsiTreeUtil.prevVisibleLeaf(prev)
        } else if (prevType == MondTypes.LBRACKET) {
            prev
        } else {
            null
        }
        if (bracket == null || bracket.node?.elementType != MondTypes.LBRACKET) return false
        val qualifier = PsiTreeUtil.prevVisibleLeaf(bracket) ?: return false
        val type = qualifier.node?.elementType ?: return false
        return type == MondTypes.IDENTIFIER || type == MondTypes.STRING
                || type == MondTypes.RPAREN || type == MondTypes.RBRACKET
    }

    /** The caret leaf itself may be the comment token, so both the leaf and its predecessor are checked. */
    private fun isComment(position: PsiElement): Boolean {
        if (isCommentToken(position)) return true
        val prev = PsiTreeUtil.prevVisibleLeaf(position)
        return prev != null && isCommentToken(prev)
    }

    private fun isCommentToken(element: PsiElement): Boolean {
        val type = element.node?.elementType ?: return false
        return type == MondTypes.LINE_COMMENT || type == MondTypes.BLOCK_COMMENT
    }

    private fun isMemberAccess(position: PsiElement): Boolean {
        val prev = PsiTreeUtil.prevVisibleLeaf(position) ?: return false
        return prev.node?.elementType == MondTypes.DOT
    }

    private fun isStringLiteral(position: PsiElement): Boolean {
        if (position.node?.elementType == MondTypes.STRING) return true
        val prev = PsiTreeUtil.prevVisibleLeaf(position) ?: return false
        return prev.node?.elementType == MondTypes.STRING
    }

    /**
     * Key position of an object initializer. A colon before the caret means the caret sits in the value part,
     * and parameter lists / function bodies inside an entry are not keys either.
     */
    private fun isObjectKey(position: PsiElement): Boolean {
        if (PsiTreeUtil.getParentOfType(position, MondParameterList::class.java) != null
                || PsiTreeUtil.getParentOfType(position, MondFunctionBody::class.java) != null) {
            return false
        }
        val entry = PsiTreeUtil.getParentOfType(position, MondObjectEntry::class.java)
        if (entry == null) {
            return PsiTreeUtil.getParentOfType(position, MondObjectInitializer::class.java) != null
        }
        val caret = position.textRange?.startOffset ?: -1
        val entryStart = entry.textRange?.startOffset ?: -1
        if (caret < 0 || entryStart < 0) return false
        var leaf = entry.firstChild
        while (leaf != null) {
            val range = leaf.textRange
            if (range == null || range.startOffset >= caret) break
            if (leaf.node?.elementType == MondTypes.COLON) return false
            leaf = PsiTreeUtil.nextVisibleLeaf(leaf)
        }
        return true
    }

    /**
     * Names the expression right after `@`. Arguments of a decorator call are excluded by tracking
     * the parenthesis depth between the `@` token and the caret.
     */
    private fun isDecoratorName(position: PsiElement): Boolean {
        val decorator = PsiTreeUtil.getParentOfType(position, MondDecorator::class.java) ?: return false
        val caret = position.textRange?.startOffset ?: -1
        if (caret < 0) return false
        var depth = 0
        var leaf = decorator.firstChild
        while (leaf != null) {
            val range = leaf.textRange
            if (range == null || range.startOffset >= caret) break
            val node = leaf.node
            if (node != null) {
                val type = node.elementType
                if (type == MondTypes.LPAREN) depth++
                else if (type == MondTypes.RPAREN) depth--
            }
            leaf = PsiTreeUtil.nextVisibleLeaf(leaf)
        }
        return depth == 0
    }
}
