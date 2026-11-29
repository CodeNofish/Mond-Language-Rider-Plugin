package cool.nofish.mondlanguage.formatting;

import com.intellij.formatting.Alignment;
import com.intellij.formatting.Block;
import com.intellij.formatting.ChildAttributes;
import com.intellij.formatting.Indent;
import com.intellij.formatting.Spacing;
import com.intellij.formatting.Wrap;
import com.intellij.lang.ASTNode;
import com.intellij.psi.TokenType;
import com.intellij.psi.codeStyle.CodeStyleSettings;
import com.intellij.psi.formatter.common.AbstractBlock;
import com.intellij.psi.tree.IElementType;
import com.intellij.psi.tree.IFileElementType;
import cool.nofish.mondlanguage.psi.MondTypes;
import org.jetbrains.annotations.NotNull;
import org.jetbrains.annotations.Nullable;

import java.util.ArrayList;
import java.util.List;
import java.util.Set;

/**
 * Block tree used by the Mond formatter. Mond expression rules are private in the grammar,
 * therefore all spacing decisions are made on token level instead of on expression nodes.
 */
public final class MondBlock extends AbstractBlock {

    private static final Spacing NONE = Spacing.createSpacing(0, 0, 0, true, 0);
    private static final Spacing SPACE = Spacing.createSpacing(1, 1, 0, true, 0);
    private static final Spacing LINE = Spacing.createSpacing(0, 0, 1, true, 0);

    private static final Set<IElementType> STATEMENT_TYPES = Set.of(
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
    );

    private static final Set<IElementType> DECLARATION_TYPES = Set.of(
            MondTypes.VAR_DECLARATION,
            MondTypes.CONST_DECLARATION,
            MondTypes.FUNCTION_DECLARATION,
            MondTypes.SEQ_DECLARATION,
            MondTypes.UDO_DECLARATION
    );

    private static final Set<IElementType> BINARY_OPERATORS = Set.of(
            MondTypes.ASSIGN, MondTypes.PLUS_EQ, MondTypes.MINUS_EQ, MondTypes.STAR_EQ,
            MondTypes.SLASH_EQ, MondTypes.PERCENT_EQ, MondTypes.AMP_EQ, MondTypes.PIPE_EQ,
            MondTypes.CARET_EQ, MondTypes.SHL_EQ, MondTypes.SHR_EQ, MondTypes.STARSTAR_EQ,
            MondTypes.EQ, MondTypes.NE, MondTypes.LT, MondTypes.GT, MondTypes.LE, MondTypes.GE,
            MondTypes.PLUS, MondTypes.MINUS, MondTypes.STAR, MondTypes.SLASH, MondTypes.PERCENT,
            MondTypes.STARSTAR, MondTypes.AND, MondTypes.OR, MondTypes.AMP, MondTypes.PIPE,
            MondTypes.CARET, MondTypes.SHL, MondTypes.SHR, MondTypes.IN, MondTypes.NOT_IN,
            MondTypes.PIPE_GT, MondTypes.QUESTION
    );

    private static final Set<IElementType> WORD_TOKENS = Set.of(
            MondTypes.IDENTIFIER, MondTypes.BACKTICK_IDENTIFIER, MondTypes.NUMBER, MondTypes.STRING,
            MondTypes.TRUE, MondTypes.FALSE, MondTypes.NULL, MondTypes.UNDEFINED, MondTypes.INFINITY,
            MondTypes.NAN, MondTypes.VAR, MondTypes.CONST, MondTypes.FUN, MondTypes.SEQ,
            MondTypes.RETURN, MondTypes.IF, MondTypes.ELSE, MondTypes.WHILE, MondTypes.FOR,
            MondTypes.FOREACH, MondTypes.SWITCH, MondTypes.CASE, MondTypes.DEFAULT, MondTypes.BREAK,
            MondTypes.CONTINUE, MondTypes.YIELD, MondTypes.IMPORT, MondTypes.FROM, MondTypes.EXPORT,
            MondTypes.IN, MondTypes.GLOBAL, MondTypes.DECLARE_GLOBALS,
            MondTypes.DEBUGGER, MondTypes.DO, MondTypes.AND, MondTypes.OR, MondTypes.NOT_IN
    );

    private final CodeStyleSettings mySettings;

    public MondBlock(@NotNull ASTNode node, @Nullable Wrap wrap, @Nullable Alignment alignment,
                     @NotNull CodeStyleSettings settings) {
        super(node, wrap, alignment);
        mySettings = settings;
    }

    @Override
    protected @NotNull List<Block> buildChildren() {
        List<Block> blocks = new ArrayList<>();
        for (ASTNode child = myNode.getFirstChildNode(); child != null; child = child.getTreeNext()) {
            if (child.getTextLength() == 0 || child.getElementType() == TokenType.WHITE_SPACE) {
                continue;
            }
            blocks.add(new MondBlock(child, null, null, mySettings));
        }
        return blocks;
    }

    @Override
    public boolean isLeaf() {
        return myNode.getFirstChildNode() == null;
    }

    @Override
    public @NotNull Indent getIndent() {
        ASTNode parent = myNode.getTreeParent();
        if (parent == null) {
            return Indent.getNoneIndent();
        }
        IElementType parentType = parent.getElementType();
        IElementType type = myNode.getElementType();

        if (parentType == MondTypes.BLOCK
                || parentType == MondTypes.SWITCH_STATEMENT
                || parentType == MondTypes.OBJECT_INITIALIZER
                || parentType == MondTypes.ARRAY_INITIALIZER
                || parentType == MondTypes.OBJECT_DESTRUCTURING
                || parentType == MondTypes.ARRAY_DESTRUCTURING
                || parentType == MondTypes.IMPORT_BINDINGS
                || parentType == MondTypes.PARAMETER_LIST
                || parentType == MondTypes.ARGUMENT_LIST) {
            return isClosingToken(type) ? Indent.getNoneIndent() : Indent.getNormalIndent();
        }
        if (parentType == MondTypes.CASE_CLAUSE) {
            return STATEMENT_TYPES.contains(type) ? Indent.getNormalIndent() : Indent.getNoneIndent();
        }
        return Indent.getNoneIndent();
    }

    @Override
    public @NotNull ChildAttributes getChildAttributes(int newChildIndex) {
        IElementType type = myNode.getElementType();
        if (type == MondTypes.BLOCK
                || type == MondTypes.SWITCH_STATEMENT
                || type == MondTypes.OBJECT_INITIALIZER
                || type == MondTypes.ARRAY_INITIALIZER
                || type == MondTypes.IMPORT_BINDINGS
                || type == MondTypes.PARAMETER_LIST
                || type == MondTypes.ARGUMENT_LIST
                || type == MondTypes.CASE_CLAUSE) {
            return new ChildAttributes(Indent.getNormalIndent(), null);
        }
        return new ChildAttributes(Indent.getNoneIndent(), null);
    }

    @Override
    public @Nullable Spacing getSpacing(@Nullable Block child1, @NotNull Block child2) {
        if (!(child1 instanceof MondBlock first) || !(child2 instanceof MondBlock second)) {
            return null;
        }
        return computeSpacing(first.myNode, second.myNode);
    }

    private Spacing computeSpacing(@NotNull ASTNode node1, @NotNull ASTNode node2) {
        ASTNode prevLeaf = lastLeaf(node1);
        ASTNode nextLeaf = firstLeaf(node2);
        IElementType prev = prevLeaf.getElementType();
        IElementType next = nextLeaf.getElementType();

        // Statements are separated by line breaks; top level declarations get blank lines.
        IElementType containerType = myNode.getElementType();
        IElementType prevNodeType = node1.getElementType();
        IElementType nextNodeType = node2.getElementType();
        if (isEmptyStatement(node2)) {
            // A lone ';' terminates the previous arrow body, keep it on the same line.
            return NONE;
        }
        if (isStatementContainer(containerType)
                && STATEMENT_TYPES.contains(prevNodeType) && STATEMENT_TYPES.contains(nextNodeType)) {
            return isTopLevel() ? topLevelSpacing(node1, node2) : LINE;
        }
        if (nextNodeType == MondTypes.CASE_CLAUSE) {
            return LINE;
        }

        // Comments own the rest of the line.
        if (prev == MondTypes.LINE_COMMENT) {
            return LINE;
        }
        if (prev == MondTypes.BLOCK_COMMENT && next == MondTypes.LINE_COMMENT) {
            return SPACE;
        }

        if (next == MondTypes.SEMICOLON || next == MondTypes.COMMA) {
            return NONE;
        }
        if (prev == MondTypes.COMMA) {
            return SPACE;
        }
        if (next == MondTypes.DOT || prev == MondTypes.DOT) {
            return NONE;
        }
        if (next == MondTypes.RBRACE) {
            ASTNode owner = nextLeaf.getTreeParent();
            IElementType ownerType = owner == null ? null : owner.getElementType();
            if (ownerType == MondTypes.BLOCK || ownerType == MondTypes.SWITCH_STATEMENT) {
                return prev == MondTypes.LBRACE ? NONE : LINE;
            }
            if (ownerType == MondTypes.OBJECT_INITIALIZER
                    && prev != MondTypes.LBRACE
                    && mySettings.getCustomSettings(MondCodeStyleSettings.class).SPACE_INSIDE_OBJECT_BRACES) {
                return SPACE;
            }
            return NONE;
        }
        if (next == MondTypes.RBRACKET || next == MondTypes.RPAREN) {
            return NONE;
        }
        if (prev == MondTypes.LPAREN || prev == MondTypes.LBRACKET) {
            return NONE;
        }

        // Colons: object entries, destructuring, case labels and ternary/slice operators.
        if (next == MondTypes.COLON) {
            return isStructuralColon(nextLeaf.getTreeParent()) ? NONE : SPACE;
        }
        if (prev == MondTypes.COLON) {
            ASTNode owner = prevLeaf.getTreeParent();
            if (owner != null && owner.getElementType() == MondTypes.CASE_CLAUSE) {
                return LINE;
            }
            if (isStructuralColon(owner)) {
                return SPACE;
            }
            return isInsideBrackets(prevLeaf) ? NONE : SPACE;
        }

        if (next == MondTypes.LPAREN) {
            return isControlKeyword(prev) ? SPACE : NONE;
        }
        if (next == MondTypes.LBRACKET) {
            return startsValue(prev) ? SPACE : NONE;
        }
        if (next == MondTypes.LBRACE) {
            return SPACE;
        }
        if (prev == MondTypes.LBRACE) {
            ASTNode owner = prevLeaf.getTreeParent();
            IElementType ownerType = owner == null ? null : owner.getElementType();
            if (ownerType == MondTypes.BLOCK || ownerType == MondTypes.SWITCH_STATEMENT) {
                return LINE;
            }
            if (ownerType == MondTypes.OBJECT_INITIALIZER
                    && mySettings.getCustomSettings(MondCodeStyleSettings.class).SPACE_INSIDE_OBJECT_BRACES) {
                return SPACE;
            }
            return NONE;
        }

        if (prev == MondTypes.RBRACE && (next == MondTypes.ELSE || next == MondTypes.WHILE)) {
            return SPACE;
        }

        // Postfix/prefix increments.
        if (prev == MondTypes.PLUS_PLUS || prev == MondTypes.MINUS_MINUS
                || next == MondTypes.PLUS_PLUS || next == MondTypes.MINUS_MINUS) {
            return NONE;
        }

        boolean prevBinary = BINARY_OPERATORS.contains(prev) && !isUnary(prevLeaf);
        boolean nextBinary = BINARY_OPERATORS.contains(next) && !isUnary(nextLeaf);
        if (prevBinary || nextBinary) {
            return SPACE;
        }

        if (prev == MondTypes.BANG || prev == MondTypes.TILDE || prev == MondTypes.AT
                || prev == MondTypes.ELLIPSIS) {
            return NONE;
        }
        if (prev == MondTypes.ARROW || next == MondTypes.ARROW) {
            return SPACE;
        }

        if (prev == MondTypes.BLOCK_COMMENT || next == MondTypes.BLOCK_COMMENT) {
            return SPACE;
        }
        if (next == MondTypes.LINE_COMMENT) {
            return SPACE;
        }

        if (WORD_TOKENS.contains(prev) && (WORD_TOKENS.contains(next) || startsValue(next))) {
            return SPACE;
        }
        return NONE;
    }

    private Spacing topLevelSpacing(@NotNull ASTNode prevNode, @NotNull ASTNode nextNode) {
        if (!DECLARATION_TYPES.contains(statementKind(prevNode))
                || !DECLARATION_TYPES.contains(statementKind(nextNode))) {
            return LINE;
        }
        int blankLines = Math.max(0, mySettings.getCustomSettings(MondCodeStyleSettings.class)
                .BLANK_LINES_BETWEEN_TOP_LEVEL_DECLARATIONS);
        return Spacing.createSpacing(0, 0, 1 + blankLines, true, blankLines);
    }

    private boolean isTopLevel() {
        return myNode.getTreeParent() == null;
    }

    private static boolean isEmptyStatement(@NotNull ASTNode node) {
        if (node.getElementType() != MondTypes.STATEMENT) {
            return false;
        }
        ASTNode onlyChild = node.getFirstChildNode();
        return onlyChild != null
                && onlyChild.getTreeNext() == null
                && onlyChild.getElementType() == MondTypes.SEMICOLON;
    }

    /**
     * Statements are wrapped into a {@code STATEMENT} node by the grammar, unwrap it for kind checks.
     */
    private static @NotNull IElementType statementKind(@NotNull ASTNode node) {
        if (node.getElementType() != MondTypes.STATEMENT) {
            return node.getElementType();
        }
        ASTNode child = node.getFirstChildNode();
        return child == null ? node.getElementType() : child.getElementType();
    }

    private static boolean isStructuralColon(@Nullable ASTNode owner) {
        if (owner == null) {
            return false;
        }
        IElementType type = owner.getElementType();
        return type == MondTypes.OBJECT_ENTRY
                || type == MondTypes.DESTRUCT_FIELD
                || type == MondTypes.OBJECT_DESTRUCTURING;
    }

    private static boolean isInsideBrackets(@NotNull ASTNode node) {
        ASTNode current = node.getTreeParent();
        while (current != null) {
            IElementType type = current.getElementType();
            if (type == MondTypes.LBRACKET) {
                return true;
            }
            if (type == MondTypes.LPAREN || type == MondTypes.LBRACE
                    || type == MondTypes.OBJECT_ENTRY || type == MondTypes.BLOCK) {
                return false;
            }
            current = current.getTreeParent();
        }
        return false;
    }

    private static boolean isStatementContainer(@Nullable IElementType type) {
        return type == MondTypes.BLOCK || type == MondTypes.CASE_CLAUSE
                || type instanceof IFileElementType;
    }

    private static boolean isControlKeyword(@Nullable IElementType type) {
        return type == MondTypes.IF || type == MondTypes.WHILE || type == MondTypes.FOR
                || type == MondTypes.FOREACH || type == MondTypes.SWITCH
                || type == MondTypes.CASE;
    }

    private static boolean startsValue(@Nullable IElementType type) {
        if (type == null) {
            return false;
        }
        return WORD_TOKENS.contains(type) || type == MondTypes.BANG || type == MondTypes.TILDE
                || type == MondTypes.LPAREN || type == MondTypes.LBRACKET
                || type == MondTypes.LBRACE || type == MondTypes.FUN || type == MondTypes.SEQ
                || BINARY_OPERATORS.contains(type) || type == MondTypes.ARROW;
    }

    private static boolean isClosingToken(@Nullable IElementType type) {
        return type == MondTypes.RBRACE || type == MondTypes.RBRACKET || type == MondTypes.RPAREN;
    }

    /**
     * {@code -}, {@code +}, {@code ++} and {@code --} can be either unary or binary.
     */
    private static boolean isUnary(@NotNull ASTNode leaf) {
        IElementType type = leaf.getElementType();
        if (type == MondTypes.BANG || type == MondTypes.TILDE) {
            return true;
        }
        if (type != MondTypes.MINUS && type != MondTypes.PLUS
                && type != MondTypes.PLUS_PLUS && type != MondTypes.MINUS_MINUS) {
            return false;
        }
        IElementType previous = previousVisibleLeafType(leaf);
        return previous == null || !isValueEnd(previous);
    }

    private static boolean isValueEnd(@Nullable IElementType type) {
        if (type == null) {
            return false;
        }
        return type == MondTypes.IDENTIFIER || type == MondTypes.BACKTICK_IDENTIFIER
                || type == MondTypes.NUMBER || type == MondTypes.STRING
                || type == MondTypes.TRUE || type == MondTypes.FALSE || type == MondTypes.NULL
                || type == MondTypes.UNDEFINED || type == MondTypes.INFINITY || type == MondTypes.NAN
                || type == MondTypes.RPAREN || type == MondTypes.RBRACKET || type == MondTypes.RBRACE
                || type == MondTypes.PLUS_PLUS || type == MondTypes.MINUS_MINUS;
    }

    private static @Nullable IElementType previousVisibleLeafType(@NotNull ASTNode node) {
        ASTNode current = node.getTreePrev();
        while (current != null) {
            if (current.getElementType() != TokenType.WHITE_SPACE && current.getTextLength() > 0) {
                return lastLeaf(current).getElementType();
            }
            current = current.getTreePrev();
        }
        ASTNode parent = node.getTreeParent();
        return parent == null ? null : previousVisibleLeafType(parent);
    }

    private static @NotNull ASTNode firstLeaf(@NotNull ASTNode node) {
        ASTNode first = node.getFirstChildNode();
        if (first == null) {
            return node;
        }
        return firstLeaf(first);
    }

    private static @NotNull ASTNode lastLeaf(@NotNull ASTNode node) {
        ASTNode last = node.getLastChildNode();
        if (last == null) {
            return node;
        }
        return lastLeaf(last);
    }
}
