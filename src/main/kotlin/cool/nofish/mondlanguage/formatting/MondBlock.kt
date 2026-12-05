package cool.nofish.mondlanguage.formatting

import com.intellij.formatting.Alignment
import com.intellij.formatting.Block
import com.intellij.formatting.ChildAttributes
import com.intellij.formatting.Indent
import com.intellij.formatting.Spacing
import com.intellij.formatting.Wrap
import com.intellij.lang.ASTNode
import com.intellij.psi.TokenType
import com.intellij.psi.codeStyle.CodeStyleSettings
import com.intellij.psi.formatter.common.AbstractBlock
import com.intellij.psi.tree.IElementType
import com.intellij.psi.tree.IFileElementType
import cool.nofish.mondlanguage.psi.MondTypes

/**
 * Block tree used by the Mond formatter. Mond expression rules are private in the grammar,
 * therefore all spacing decisions are made on token level instead of on expression nodes.
 */
class MondBlock(
    node: ASTNode,
    wrap: Wrap?,
    alignment: Alignment?,
    private val mySettings: CodeStyleSettings
) : AbstractBlock(node, wrap, alignment) {

    override fun buildChildren(): MutableList<Block> {
        val blocks = mutableListOf<Block>()
        var child = myNode.getFirstChildNode()
        while (child != null) {
            if (child.getTextLength() == 0 || child.getElementType() == TokenType.WHITE_SPACE) {
                child = child.getTreeNext()
                continue
            }
            blocks.add(MondBlock(child, null, null, mySettings))
            child = child.getTreeNext()
        }
        return blocks
    }

    override fun isLeaf(): Boolean = myNode.getFirstChildNode() == null

    override fun getIndent(): Indent {
        val parent = myNode.getTreeParent() ?: return Indent.getNoneIndent()
        val parentType = parent.getElementType()
        val type = myNode.getElementType()

        if (parentType == MondTypes.BLOCK ||
            parentType == MondTypes.SWITCH_STATEMENT ||
            parentType == MondTypes.OBJECT_INITIALIZER ||
            parentType == MondTypes.ARRAY_INITIALIZER ||
            parentType == MondTypes.OBJECT_DESTRUCTURING ||
            parentType == MondTypes.ARRAY_DESTRUCTURING ||
            parentType == MondTypes.IMPORT_BINDINGS ||
            parentType == MondTypes.PARAMETER_LIST ||
            parentType == MondTypes.ARGUMENT_LIST
        ) {
            return if (isClosingToken(type)) Indent.getNoneIndent() else Indent.getNormalIndent()
        }
        if (parentType == MondTypes.CASE_CLAUSE) {
            return if (STATEMENT_TYPES.contains(type)) Indent.getNormalIndent() else Indent.getNoneIndent()
        }
        return Indent.getNoneIndent()
    }

    override fun getChildAttributes(newChildIndex: Int): ChildAttributes {
        val type = myNode.getElementType()
        if (type == MondTypes.BLOCK ||
            type == MondTypes.SWITCH_STATEMENT ||
            type == MondTypes.OBJECT_INITIALIZER ||
            type == MondTypes.ARRAY_INITIALIZER ||
            type == MondTypes.IMPORT_BINDINGS ||
            type == MondTypes.PARAMETER_LIST ||
            type == MondTypes.ARGUMENT_LIST ||
            type == MondTypes.CASE_CLAUSE
        ) {
            return ChildAttributes(Indent.getNormalIndent(), null)
        }
        return ChildAttributes(Indent.getNoneIndent(), null)
    }

    override fun getSpacing(child1: Block?, child2: Block): Spacing? {
        val first = child1 as? MondBlock ?: return null
        val second = child2 as? MondBlock ?: return null
        return computeSpacing(first.myNode, second.myNode)
    }

    private fun computeSpacing(node1: ASTNode, node2: ASTNode): Spacing {
        val prevLeaf = lastLeaf(node1)
        val nextLeaf = firstLeaf(node2)
        val prev = prevLeaf.getElementType()
        val next = nextLeaf.getElementType()

        // Statements are separated by line breaks; top level declarations get blank lines.
        val containerType = myNode.getElementType()
        val prevNodeType = node1.getElementType()
        val nextNodeType = node2.getElementType()
        if (isEmptyStatement(node2)) {
            // A lone ';' terminates the previous arrow body, keep it on the same line.
            return NONE
        }
        if (isStatementContainer(containerType) &&
            STATEMENT_TYPES.contains(prevNodeType) && STATEMENT_TYPES.contains(nextNodeType)
        ) {
            return if (isTopLevel()) topLevelSpacing(node1, node2) else LINE
        }
        if (nextNodeType == MondTypes.CASE_CLAUSE) {
            return LINE
        }

        // Comments own the rest of the line.
        if (prev == MondTypes.LINE_COMMENT) {
            return LINE
        }
        if (prev == MondTypes.BLOCK_COMMENT && next == MondTypes.LINE_COMMENT) {
            return SPACE
        }

        if (next == MondTypes.SEMICOLON || next == MondTypes.COMMA) {
            return NONE
        }
        if (prev == MondTypes.COMMA) {
            return SPACE
        }
        if (next == MondTypes.DOT || prev == MondTypes.DOT) {
            return NONE
        }
        if (next == MondTypes.RBRACE) {
            val owner = nextLeaf.getTreeParent()
            val ownerType = owner?.getElementType()
            if (ownerType == MondTypes.BLOCK || ownerType == MondTypes.SWITCH_STATEMENT) {
                return if (prev == MondTypes.LBRACE) NONE else LINE
            }
            if (ownerType == MondTypes.OBJECT_INITIALIZER &&
                prev != MondTypes.LBRACE &&
                mySettings.getCustomSettings(MondCodeStyleSettings::class.java).SPACE_INSIDE_OBJECT_BRACES
            ) {
                return SPACE
            }
            return NONE
        }
        if (next == MondTypes.RBRACKET || next == MondTypes.RPAREN) {
            return NONE
        }
        if (prev == MondTypes.LPAREN || prev == MondTypes.LBRACKET) {
            return NONE
        }

        // Colons: object entries, destructuring, case labels and ternary/slice operators.
        if (next == MondTypes.COLON) {
            return if (isStructuralColon(nextLeaf.getTreeParent())) NONE else SPACE
        }
        if (prev == MondTypes.COLON) {
            val owner = prevLeaf.getTreeParent()
            if (owner != null && owner.getElementType() == MondTypes.CASE_CLAUSE) {
                return LINE
            }
            if (isStructuralColon(owner)) {
                return SPACE
            }
            return if (isInsideBrackets(prevLeaf)) NONE else SPACE
        }

        if (next == MondTypes.LPAREN) {
            return if (isControlKeyword(prev)) SPACE else NONE
        }
        if (next == MondTypes.LBRACKET) {
            return if (startsValue(prev)) SPACE else NONE
        }
        if (next == MondTypes.LBRACE) {
            return SPACE
        }
        if (prev == MondTypes.LBRACE) {
            val owner = prevLeaf.getTreeParent()
            val ownerType = owner?.getElementType()
            if (ownerType == MondTypes.BLOCK || ownerType == MondTypes.SWITCH_STATEMENT) {
                return LINE
            }
            if (ownerType == MondTypes.OBJECT_INITIALIZER &&
                mySettings.getCustomSettings(MondCodeStyleSettings::class.java).SPACE_INSIDE_OBJECT_BRACES
            ) {
                return SPACE
            }
            return NONE
        }

        if (prev == MondTypes.RBRACE && (next == MondTypes.ELSE || next == MondTypes.WHILE)) {
            return SPACE
        }

        // Postfix/prefix increments.
        if (prev == MondTypes.PLUS_PLUS || prev == MondTypes.MINUS_MINUS ||
            next == MondTypes.PLUS_PLUS || next == MondTypes.MINUS_MINUS
        ) {
            return NONE
        }

        val prevBinary = BINARY_OPERATORS.contains(prev) && !isUnary(prevLeaf)
        val nextBinary = BINARY_OPERATORS.contains(next) && !isUnary(nextLeaf)
        if (prevBinary || nextBinary) {
            return SPACE
        }

        if (prev == MondTypes.BANG || prev == MondTypes.TILDE || prev == MondTypes.AT ||
            prev == MondTypes.ELLIPSIS
        ) {
            return NONE
        }
        if (prev == MondTypes.ARROW || next == MondTypes.ARROW) {
            return SPACE
        }

        if (prev == MondTypes.BLOCK_COMMENT || next == MondTypes.BLOCK_COMMENT) {
            return SPACE
        }
        if (next == MondTypes.LINE_COMMENT) {
            return SPACE
        }

        if (WORD_TOKENS.contains(prev) && (WORD_TOKENS.contains(next) || startsValue(next))) {
            return SPACE
        }
        return NONE
    }

    private fun topLevelSpacing(prevNode: ASTNode, nextNode: ASTNode): Spacing {
        if (!DECLARATION_TYPES.contains(statementKind(prevNode)) ||
            !DECLARATION_TYPES.contains(statementKind(nextNode))
        ) {
            return LINE
        }
        val blankLines = maxOf(
            0,
            mySettings.getCustomSettings(MondCodeStyleSettings::class.java)
                .BLANK_LINES_BETWEEN_TOP_LEVEL_DECLARATIONS
        )
        return Spacing.createSpacing(0, 0, 1 + blankLines, true, blankLines)
    }

    private fun isTopLevel(): Boolean = myNode.getTreeParent() == null

    companion object {
        private val NONE = Spacing.createSpacing(0, 0, 0, true, 0)
        private val SPACE = Spacing.createSpacing(1, 1, 0, true, 0)
        private val LINE = Spacing.createSpacing(0, 0, 1, true, 0)

        private val STATEMENT_TYPES = setOf(
            MondTypes.VAR_DECLARATION,
            MondTypes.CONST_DECLARATION,
            MondTypes.FUNCTION_DECLARATION,
            MondTypes.SEQ_DECLARATION,
            MondTypes.UDO_DECLARATION,
            MondTypes.EXPRESSION_STATEMENT,
            MondTypes.IF_STATEMENT,
            MondTypes.FOR_STATEMENT,
            MondTypes.FOREACH_STATEMENT,
            MondTypes.WHILE_STATEMENT,
            MondTypes.DO_WHILE_STATEMENT,
            MondTypes.SWITCH_STATEMENT,
            MondTypes.RETURN_STATEMENT,
            MondTypes.BREAK_STATEMENT,
            MondTypes.CONTINUE_STATEMENT,
            MondTypes.YIELD_STATEMENT,
            MondTypes.DEBUGGER_STATEMENT,
            MondTypes.IMPORT_STATEMENT,
            MondTypes.FROM_IMPORT_STATEMENT,
            MondTypes.EXPORT_STATEMENT,
            MondTypes.DECLARE_GLOBALS_STATEMENT,
            MondTypes.DECORATOR_STATEMENT,
            MondTypes.BLOCK,
            MondTypes.STATEMENT
        )

        private val DECLARATION_TYPES = setOf(
            MondTypes.VAR_DECLARATION,
            MondTypes.CONST_DECLARATION,
            MondTypes.FUNCTION_DECLARATION,
            MondTypes.SEQ_DECLARATION,
            MondTypes.UDO_DECLARATION
        )

        private val BINARY_OPERATORS = setOf(
            MondTypes.ASSIGN, MondTypes.PLUS_EQ, MondTypes.MINUS_EQ, MondTypes.STAR_EQ,
            MondTypes.SLASH_EQ, MondTypes.PERCENT_EQ, MondTypes.AMP_EQ, MondTypes.PIPE_EQ,
            MondTypes.CARET_EQ, MondTypes.SHL_EQ, MondTypes.SHR_EQ, MondTypes.STARSTAR_EQ,
            MondTypes.EQ, MondTypes.NE, MondTypes.LT, MondTypes.GT, MondTypes.LE, MondTypes.GE,
            MondTypes.PLUS, MondTypes.MINUS, MondTypes.STAR, MondTypes.SLASH, MondTypes.PERCENT,
            MondTypes.STARSTAR, MondTypes.AND, MondTypes.OR, MondTypes.AMP, MondTypes.PIPE,
            MondTypes.CARET, MondTypes.SHL, MondTypes.SHR, MondTypes.IN, MondTypes.NOT_IN,
            MondTypes.PIPE_GT, MondTypes.QUESTION
        )

        private val WORD_TOKENS = setOf(
            MondTypes.IDENTIFIER, MondTypes.BACKTICK_IDENTIFIER, MondTypes.NUMBER, MondTypes.STRING,
            MondTypes.TRUE, MondTypes.FALSE, MondTypes.NULL, MondTypes.UNDEFINED, MondTypes.INFINITY,
            MondTypes.NAN, MondTypes.VAR, MondTypes.CONST, MondTypes.FUN, MondTypes.SEQ,
            MondTypes.RETURN, MondTypes.IF, MondTypes.ELSE, MondTypes.WHILE, MondTypes.FOR,
            MondTypes.FOREACH, MondTypes.SWITCH, MondTypes.CASE, MondTypes.DEFAULT, MondTypes.BREAK,
            MondTypes.CONTINUE, MondTypes.YIELD, MondTypes.IMPORT, MondTypes.FROM, MondTypes.EXPORT,
            MondTypes.IN, MondTypes.GLOBAL, MondTypes.DECLARE_GLOBALS,
            MondTypes.DEBUGGER, MondTypes.DO, MondTypes.AND, MondTypes.OR, MondTypes.NOT_IN
        )

        private fun isEmptyStatement(node: ASTNode): Boolean {
            if (node.getElementType() != MondTypes.STATEMENT) {
                return false
            }
            val onlyChild = node.getFirstChildNode()
            return onlyChild != null &&
                onlyChild.getTreeNext() == null &&
                onlyChild.getElementType() == MondTypes.SEMICOLON
        }

        /**
         * Statements are wrapped into a [MondTypes.STATEMENT] node by the grammar, unwrap it for kind checks.
         */
        private fun statementKind(node: ASTNode): IElementType {
            if (node.getElementType() != MondTypes.STATEMENT) {
                return node.getElementType()
            }
            val child = node.getFirstChildNode()
            return child?.getElementType() ?: node.getElementType()
        }

        private fun isStructuralColon(owner: ASTNode?): Boolean {
            if (owner == null) {
                return false
            }
            val type = owner.getElementType()
            return type == MondTypes.OBJECT_ENTRY ||
                type == MondTypes.DESTRUCT_FIELD ||
                type == MondTypes.OBJECT_DESTRUCTURING
        }

        private fun isInsideBrackets(node: ASTNode): Boolean {
            var current = node.getTreeParent()
            while (current != null) {
                val type = current.getElementType()
                if (type == MondTypes.LBRACKET) {
                    return true
                }
                if (type == MondTypes.LPAREN || type == MondTypes.LBRACE ||
                    type == MondTypes.OBJECT_ENTRY || type == MondTypes.BLOCK
                ) {
                    return false
                }
                current = current.getTreeParent()
            }
            return false
        }

        private fun isStatementContainer(type: IElementType?): Boolean {
            return type == MondTypes.BLOCK || type == MondTypes.CASE_CLAUSE ||
                type is IFileElementType
        }

        private fun isControlKeyword(type: IElementType?): Boolean {
            return type == MondTypes.IF || type == MondTypes.WHILE || type == MondTypes.FOR ||
                type == MondTypes.FOREACH || type == MondTypes.SWITCH ||
                type == MondTypes.CASE
        }

        private fun startsValue(type: IElementType?): Boolean {
            if (type == null) {
                return false
            }
            return WORD_TOKENS.contains(type) || type == MondTypes.BANG || type == MondTypes.TILDE ||
                type == MondTypes.LPAREN || type == MondTypes.LBRACKET ||
                type == MondTypes.LBRACE || type == MondTypes.FUN || type == MondTypes.SEQ ||
                BINARY_OPERATORS.contains(type) || type == MondTypes.ARROW
        }

        private fun isClosingToken(type: IElementType?): Boolean {
            return type == MondTypes.RBRACE || type == MondTypes.RBRACKET || type == MondTypes.RPAREN
        }

        /**
         * `-`, `+`, `++` and `--` can be either unary or binary.
         */
        private fun isUnary(leaf: ASTNode): Boolean {
            val type = leaf.getElementType()
            if (type == MondTypes.BANG || type == MondTypes.TILDE) {
                return true
            }
            if (type != MondTypes.MINUS && type != MondTypes.PLUS &&
                type != MondTypes.PLUS_PLUS && type != MondTypes.MINUS_MINUS
            ) {
                return false
            }
            val previous = previousVisibleLeafType(leaf)
            return previous == null || !isValueEnd(previous)
        }

        private fun isValueEnd(type: IElementType?): Boolean {
            if (type == null) {
                return false
            }
            return type == MondTypes.IDENTIFIER || type == MondTypes.BACKTICK_IDENTIFIER ||
                type == MondTypes.NUMBER || type == MondTypes.STRING ||
                type == MondTypes.TRUE || type == MondTypes.FALSE || type == MondTypes.NULL ||
                type == MondTypes.UNDEFINED || type == MondTypes.INFINITY || type == MondTypes.NAN ||
                type == MondTypes.RPAREN || type == MondTypes.RBRACKET || type == MondTypes.RBRACE ||
                type == MondTypes.PLUS_PLUS || type == MondTypes.MINUS_MINUS
        }

        private fun previousVisibleLeafType(node: ASTNode): IElementType? {
            var current = node.getTreePrev()
            while (current != null) {
                if (current.getElementType() != TokenType.WHITE_SPACE && current.getTextLength() > 0) {
                    return lastLeaf(current).getElementType()
                }
                current = current.getTreePrev()
            }
            val parent = node.getTreeParent()
            return if (parent == null) null else previousVisibleLeafType(parent)
        }

        private fun firstLeaf(node: ASTNode): ASTNode {
            val first = node.getFirstChildNode()
            return if (first == null) node else firstLeaf(first)
        }

        private fun lastLeaf(node: ASTNode): ASTNode {
            val last = node.getLastChildNode()
            return if (last == null) node else lastLeaf(last)
        }
    }
}
