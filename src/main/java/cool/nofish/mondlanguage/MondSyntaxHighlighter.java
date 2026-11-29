package cool.nofish.mondlanguage;

import com.intellij.lexer.Lexer;
import com.intellij.openapi.editor.DefaultLanguageHighlighterColors;
import com.intellij.openapi.editor.colors.TextAttributesKey;
import com.intellij.openapi.fileTypes.SyntaxHighlighter;
import com.intellij.openapi.fileTypes.SyntaxHighlighterBase;
import com.intellij.psi.tree.IElementType;
import com.intellij.psi.tree.TokenSet;
import cool.nofish.mondlanguage.psi.MondTypes;
import org.jetbrains.annotations.NotNull;

public class MondSyntaxHighlighter extends SyntaxHighlighterBase {
    public static final TextAttributesKey KEYWORD = TextAttributesKey.createTextAttributesKey(
            "MOND_KEYWORD", DefaultLanguageHighlighterColors.KEYWORD);
    public static final TextAttributesKey CONSTANT = TextAttributesKey.createTextAttributesKey(
            "MOND_CONSTANT", DefaultLanguageHighlighterColors.CONSTANT);
    public static final TextAttributesKey NUMBER = TextAttributesKey.createTextAttributesKey(
            "MOND_NUMBER", DefaultLanguageHighlighterColors.NUMBER);
    public static final TextAttributesKey STRING = TextAttributesKey.createTextAttributesKey(
            "MOND_STRING", DefaultLanguageHighlighterColors.STRING);
    public static final TextAttributesKey LINE_COMMENT = TextAttributesKey.createTextAttributesKey(
            "MOND_LINE_COMMENT", DefaultLanguageHighlighterColors.LINE_COMMENT);
    public static final TextAttributesKey BLOCK_COMMENT = TextAttributesKey.createTextAttributesKey(
            "MOND_BLOCK_COMMENT", DefaultLanguageHighlighterColors.BLOCK_COMMENT);
    public static final TextAttributesKey OPERATOR = TextAttributesKey.createTextAttributesKey("MOND_OPERATOR");
    public static final TextAttributesKey BRACES = TextAttributesKey.createTextAttributesKey(
            "MOND_BRACES", DefaultLanguageHighlighterColors.BRACES);
    public static final TextAttributesKey BRACKETS = TextAttributesKey.createTextAttributesKey(
            "MOND_BRACKETS", DefaultLanguageHighlighterColors.BRACKETS);
    public static final TextAttributesKey PARENTHESES = TextAttributesKey.createTextAttributesKey(
            "MOND_PARENTHESES", DefaultLanguageHighlighterColors.PARENTHESES);
    public static final TextAttributesKey COMMA = TextAttributesKey.createTextAttributesKey(
            "MOND_COMMA", DefaultLanguageHighlighterColors.COMMA);
    public static final TextAttributesKey SEMICOLON = TextAttributesKey.createTextAttributesKey(
            "MOND_SEMICOLON", DefaultLanguageHighlighterColors.SEMICOLON);
    public static final TextAttributesKey IDENTIFIER = TextAttributesKey.createTextAttributesKey(
            "MOND_IDENTIFIER", DefaultLanguageHighlighterColors.IDENTIFIER);
    public static final TextAttributesKey LOCAL_VARIABLE = TextAttributesKey.createTextAttributesKey(
            "MOND_LOCAL_VARIABLE", DefaultLanguageHighlighterColors.LOCAL_VARIABLE);
    public static final TextAttributesKey PARAMETER = TextAttributesKey.createTextAttributesKey(
            "MOND_PARAMETER", DefaultLanguageHighlighterColors.PARAMETER);
    public static final TextAttributesKey IMPORT_BINDING = TextAttributesKey.createTextAttributesKey(
            "MOND_IMPORT_BINDING", DefaultLanguageHighlighterColors.STATIC_FIELD);
    public static final TextAttributesKey CONST_DECLARATION = TextAttributesKey.createTextAttributesKey(
            "MOND_CONST_DECLARATION", DefaultLanguageHighlighterColors.CONSTANT);
    public static final TextAttributesKey BUILTIN = TextAttributesKey.createTextAttributesKey(
            "MOND_BUILTIN", DefaultLanguageHighlighterColors.PREDEFINED_SYMBOL);
    public static final TextAttributesKey DECORATOR = TextAttributesKey.createTextAttributesKey(
            "MOND_DECORATOR", DefaultLanguageHighlighterColors.METADATA);
    public static final TextAttributesKey HOST_GLOBAL = TextAttributesKey.createTextAttributesKey(
            "MOND_HOST_GLOBAL", DefaultLanguageHighlighterColors.PREDEFINED_SYMBOL);

    private static final TokenSet KEYWORDS = TokenSet.create(
            MondTypes.VAR, MondTypes.CONST, MondTypes.FUN, MondTypes.RETURN, MondTypes.SEQ,
            MondTypes.YIELD, MondTypes.IF, MondTypes.ELSE, MondTypes.FOR, MondTypes.FOREACH,
            MondTypes.IN, MondTypes.WHILE, MondTypes.DO, MondTypes.BREAK, MondTypes.CONTINUE,
            MondTypes.SWITCH, MondTypes.CASE, MondTypes.DEFAULT, MondTypes.DEBUGGER,
            MondTypes.IMPORT, MondTypes.FROM, MondTypes.EXPORT, MondTypes.DECLARE_GLOBALS);

    private static final TokenSet CONSTANTS = TokenSet.create(
            MondTypes.GLOBAL, MondTypes.UNDEFINED, MondTypes.NULL, MondTypes.TRUE,
            MondTypes.FALSE, MondTypes.NAN, MondTypes.INFINITY);

    private static final TokenSet OPERATORS = TokenSet.create(
            MondTypes.PLUS, MondTypes.MINUS, MondTypes.STAR, MondTypes.SLASH, MondTypes.PERCENT,
            MondTypes.STARSTAR, MondTypes.PLUS_PLUS, MondTypes.MINUS_MINUS, MondTypes.TILDE,
            MondTypes.BANG, MondTypes.AMP, MondTypes.PIPE, MondTypes.CARET, MondTypes.LT,
            MondTypes.GT, MondTypes.LE, MondTypes.GE, MondTypes.SHL, MondTypes.SHR,
            MondTypes.EQ, MondTypes.NE, MondTypes.AND, MondTypes.OR, MondTypes.NOT_IN,
            MondTypes.ASSIGN, MondTypes.PLUS_EQ, MondTypes.MINUS_EQ, MondTypes.STAR_EQ,
            MondTypes.SLASH_EQ, MondTypes.PERCENT_EQ, MondTypes.STARSTAR_EQ, MondTypes.AMP_EQ,
            MondTypes.PIPE_EQ, MondTypes.CARET_EQ, MondTypes.SHL_EQ, MondTypes.SHR_EQ,
            MondTypes.ARROW, MondTypes.PIPE_GT, MondTypes.QUESTION, MondTypes.COLON,
            MondTypes.DOT, MondTypes.ELLIPSIS, MondTypes.UDO_OP, MondTypes.AT);

    @NotNull
    @Override
    public Lexer getHighlightingLexer() {
        return new MondLexerAdapter();
    }

    @Override
    public TextAttributesKey @NotNull [] getTokenHighlights(IElementType tokenType) {
        if (KEYWORDS.contains(tokenType)) return pack(KEYWORD);
        if (CONSTANTS.contains(tokenType)) return pack(CONSTANT);
        if (MondTypes.NUMBER.equals(tokenType)) return pack(NUMBER);
        if (MondTypes.STRING.equals(tokenType)) return pack(STRING);
        if (MondTypes.LINE_COMMENT.equals(tokenType)) return pack(LINE_COMMENT);
        if (MondTypes.BLOCK_COMMENT.equals(tokenType)) return pack(BLOCK_COMMENT);
        if (MondTypes.LBRACE.equals(tokenType) || MondTypes.RBRACE.equals(tokenType)) return pack(BRACES);
        if (MondTypes.LBRACKET.equals(tokenType) || MondTypes.RBRACKET.equals(tokenType)) return pack(BRACKETS);
        if (MondTypes.LPAREN.equals(tokenType) || MondTypes.RPAREN.equals(tokenType)) return pack(PARENTHESES);
        if (MondTypes.COMMA.equals(tokenType)) return pack(COMMA);
        if (MondTypes.SEMICOLON.equals(tokenType)) return pack(SEMICOLON);
        if (OPERATORS.contains(tokenType)) return pack(OPERATOR);
        if (MondTypes.IDENTIFIER.equals(tokenType) || MondTypes.BACKTICK_IDENTIFIER.equals(tokenType)) return pack(IDENTIFIER);
        return TextAttributesKey.EMPTY_ARRAY;
    }
}
