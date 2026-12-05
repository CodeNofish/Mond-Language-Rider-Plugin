package cool.nofish.mondlanguage

import com.intellij.lexer.Lexer
import com.intellij.openapi.editor.DefaultLanguageHighlighterColors
import com.intellij.openapi.editor.colors.TextAttributesKey
import com.intellij.openapi.fileTypes.SyntaxHighlighterBase
import com.intellij.psi.tree.IElementType
import com.intellij.psi.tree.TokenSet
import cool.nofish.mondlanguage.psi.MondTypes

class MondSyntaxHighlighter : SyntaxHighlighterBase() {
    companion object {
        @JvmField
        val KEYWORD: TextAttributesKey = TextAttributesKey.createTextAttributesKey(
            "MOND_KEYWORD", DefaultLanguageHighlighterColors.KEYWORD
        )

        @JvmField
        val CONSTANT: TextAttributesKey = TextAttributesKey.createTextAttributesKey(
            "MOND_CONSTANT", DefaultLanguageHighlighterColors.CONSTANT
        )

        @JvmField
        val NUMBER: TextAttributesKey = TextAttributesKey.createTextAttributesKey(
            "MOND_NUMBER", DefaultLanguageHighlighterColors.NUMBER
        )

        @JvmField
        val STRING: TextAttributesKey = TextAttributesKey.createTextAttributesKey(
            "MOND_STRING", DefaultLanguageHighlighterColors.STRING
        )

        @JvmField
        val LINE_COMMENT: TextAttributesKey = TextAttributesKey.createTextAttributesKey(
            "MOND_LINE_COMMENT", DefaultLanguageHighlighterColors.LINE_COMMENT
        )

        @JvmField
        val BLOCK_COMMENT: TextAttributesKey = TextAttributesKey.createTextAttributesKey(
            "MOND_BLOCK_COMMENT", DefaultLanguageHighlighterColors.BLOCK_COMMENT
        )

        @JvmField
        val OPERATOR: TextAttributesKey = TextAttributesKey.createTextAttributesKey("MOND_OPERATOR")

        @JvmField
        val BRACES: TextAttributesKey = TextAttributesKey.createTextAttributesKey(
            "MOND_BRACES", DefaultLanguageHighlighterColors.BRACES
        )

        @JvmField
        val BRACKETS: TextAttributesKey = TextAttributesKey.createTextAttributesKey(
            "MOND_BRACKETS", DefaultLanguageHighlighterColors.BRACKETS
        )

        @JvmField
        val PARENTHESES: TextAttributesKey = TextAttributesKey.createTextAttributesKey(
            "MOND_PARENTHESES", DefaultLanguageHighlighterColors.PARENTHESES
        )

        @JvmField
        val COMMA: TextAttributesKey = TextAttributesKey.createTextAttributesKey(
            "MOND_COMMA", DefaultLanguageHighlighterColors.COMMA
        )

        @JvmField
        val SEMICOLON: TextAttributesKey = TextAttributesKey.createTextAttributesKey(
            "MOND_SEMICOLON", DefaultLanguageHighlighterColors.SEMICOLON
        )

        @JvmField
        val IDENTIFIER: TextAttributesKey = TextAttributesKey.createTextAttributesKey(
            "MOND_IDENTIFIER", DefaultLanguageHighlighterColors.IDENTIFIER
        )

        @JvmField
        val LOCAL_VARIABLE: TextAttributesKey = TextAttributesKey.createTextAttributesKey(
            "MOND_LOCAL_VARIABLE", DefaultLanguageHighlighterColors.LOCAL_VARIABLE
        )

        @JvmField
        val PARAMETER: TextAttributesKey = TextAttributesKey.createTextAttributesKey(
            "MOND_PARAMETER", DefaultLanguageHighlighterColors.PARAMETER
        )

        @JvmField
        val IMPORT_BINDING: TextAttributesKey = TextAttributesKey.createTextAttributesKey(
            "MOND_IMPORT_BINDING", DefaultLanguageHighlighterColors.STATIC_FIELD
        )

        @JvmField
        val CONST_DECLARATION: TextAttributesKey = TextAttributesKey.createTextAttributesKey(
            "MOND_CONST_DECLARATION", DefaultLanguageHighlighterColors.CONSTANT
        )

        @JvmField
        val BUILTIN: TextAttributesKey = TextAttributesKey.createTextAttributesKey(
            "MOND_BUILTIN", DefaultLanguageHighlighterColors.PREDEFINED_SYMBOL
        )

        @JvmField
        val DECORATOR: TextAttributesKey = TextAttributesKey.createTextAttributesKey(
            "MOND_DECORATOR", DefaultLanguageHighlighterColors.METADATA
        )

        @JvmField
        val HOST_GLOBAL: TextAttributesKey = TextAttributesKey.createTextAttributesKey(
            "MOND_HOST_GLOBAL", DefaultLanguageHighlighterColors.PREDEFINED_SYMBOL
        )

        private val KEYWORDS = TokenSet.create(
            MondTypes.VAR, MondTypes.CONST, MondTypes.FUN, MondTypes.RETURN, MondTypes.SEQ,
            MondTypes.YIELD, MondTypes.IF, MondTypes.ELSE, MondTypes.FOR, MondTypes.FOREACH,
            MondTypes.IN, MondTypes.WHILE, MondTypes.DO, MondTypes.BREAK, MondTypes.CONTINUE,
            MondTypes.SWITCH, MondTypes.CASE, MondTypes.DEFAULT, MondTypes.DEBUGGER,
            MondTypes.IMPORT, MondTypes.FROM, MondTypes.EXPORT, MondTypes.DECLARE_GLOBALS
        )

        private val CONSTANTS = TokenSet.create(
            MondTypes.GLOBAL, MondTypes.UNDEFINED, MondTypes.NULL, MondTypes.TRUE,
            MondTypes.FALSE, MondTypes.NAN, MondTypes.INFINITY
        )

        private val OPERATORS = TokenSet.create(
            MondTypes.PLUS, MondTypes.MINUS, MondTypes.STAR, MondTypes.SLASH, MondTypes.PERCENT,
            MondTypes.STARSTAR, MondTypes.PLUS_PLUS, MondTypes.MINUS_MINUS, MondTypes.TILDE,
            MondTypes.BANG, MondTypes.AMP, MondTypes.PIPE, MondTypes.CARET, MondTypes.LT,
            MondTypes.GT, MondTypes.LE, MondTypes.GE, MondTypes.SHL, MondTypes.SHR,
            MondTypes.EQ, MondTypes.NE, MondTypes.AND, MondTypes.OR, MondTypes.NOT_IN,
            MondTypes.ASSIGN, MondTypes.PLUS_EQ, MondTypes.MINUS_EQ, MondTypes.STAR_EQ,
            MondTypes.SLASH_EQ, MondTypes.PERCENT_EQ, MondTypes.STARSTAR_EQ, MondTypes.AMP_EQ,
            MondTypes.PIPE_EQ, MondTypes.CARET_EQ, MondTypes.SHL_EQ, MondTypes.SHR_EQ,
            MondTypes.ARROW, MondTypes.PIPE_GT, MondTypes.QUESTION, MondTypes.COLON,
            MondTypes.DOT, MondTypes.ELLIPSIS, MondTypes.UDO_OP, MondTypes.AT
        )
    }

    override fun getHighlightingLexer(): Lexer = MondLexerAdapter()

    override fun getTokenHighlights(tokenType: IElementType): Array<TextAttributesKey> {
        if (KEYWORDS.contains(tokenType)) return pack(KEYWORD)
        if (CONSTANTS.contains(tokenType)) return pack(CONSTANT)
        if (MondTypes.NUMBER == tokenType) return pack(NUMBER)
        if (MondTypes.STRING == tokenType) return pack(STRING)
        if (MondTypes.LINE_COMMENT == tokenType) return pack(LINE_COMMENT)
        if (MondTypes.BLOCK_COMMENT == tokenType) return pack(BLOCK_COMMENT)
        if (MondTypes.LBRACE == tokenType || MondTypes.RBRACE == tokenType) return pack(BRACES)
        if (MondTypes.LBRACKET == tokenType || MondTypes.RBRACKET == tokenType) return pack(BRACKETS)
        if (MondTypes.LPAREN == tokenType || MondTypes.RPAREN == tokenType) return pack(PARENTHESES)
        if (MondTypes.COMMA == tokenType) return pack(COMMA)
        if (MondTypes.SEMICOLON == tokenType) return pack(SEMICOLON)
        if (OPERATORS.contains(tokenType)) return pack(OPERATOR)
        if (MondTypes.IDENTIFIER == tokenType || MondTypes.BACKTICK_IDENTIFIER == tokenType) return pack(IDENTIFIER)
        return TextAttributesKey.EMPTY_ARRAY
    }
}
