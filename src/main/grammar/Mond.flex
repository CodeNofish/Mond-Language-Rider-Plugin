package cool.nofish.mondlanguage;

import com.intellij.lexer.FlexLexer;
import com.intellij.psi.tree.IElementType;
import com.intellij.psi.TokenType;
import cool.nofish.mondlanguage.psi.MondTypes;

%%

%{
  private int commentDepth = 0;
%}

%class MondLexer
%implements FlexLexer
%unicode
%function advance
%type IElementType
%eof{ return;
%eof}

%xstate BLOCK_COMMENT

WHITE_SPACE      = [\ \t\f\r\n]+
IDENTIFIER       = [[:letter:]_][[:letter:][:digit:]_]*
BACKTICK_IDENTIFIER = "`" [[:letter:][:digit:]_]* "`"
DEC_DIGITS       = [0-9](_?[0-9])*
HEX_DIGITS       = [0-9a-fA-F](_?[0-9a-fA-F])*
BIN_DIGITS       = [01](_?[01])*
NUMBER           = 0[bB]{BIN_DIGITS}|0[xX]{HEX_DIGITS}|{DEC_DIGITS}(\.{DEC_DIGITS})?([eE][+-]?{DEC_DIGITS})?
STRING           = \"([^\"\\]|\\[\\/'\"bfnrt]|\\u[0-9a-fA-F]{4})*\"|'([^'\\]|\\[\\/'\"bfnrt]|\\u[0-9a-fA-F]{4})*'
OP_CHAR          = [.+\-*/%&\^~<>=!?@#$~\\] | "|"
OP_CHAR_NO_AT    = [.+\-*/%&\^~<>=!?#$~\\] | "|"
UDO_OP           = {OP_CHAR_NO_AT}{OP_CHAR}*

%%

<YYINITIAL> {WHITE_SPACE}            { return TokenType.WHITE_SPACE; }
<YYINITIAL> "//"[^\r\n]*             { return MondTypes.LINE_COMMENT; }
<YYINITIAL> "/*"                     { commentDepth = 1; yybegin(BLOCK_COMMENT); return MondTypes.BLOCK_COMMENT; }

<BLOCK_COMMENT> "/*"                 { commentDepth++; return MondTypes.BLOCK_COMMENT; }
<BLOCK_COMMENT> "*/"                 { commentDepth--; if (commentDepth == 0) yybegin(YYINITIAL); return MondTypes.BLOCK_COMMENT; }
<BLOCK_COMMENT> [^]                  { return MondTypes.BLOCK_COMMENT; }

<YYINITIAL> "var"                    { return MondTypes.VAR; }
<YYINITIAL> "const"                  { return MondTypes.CONST; }
<YYINITIAL> "fun"                    { return MondTypes.FUN; }
<YYINITIAL> "seq"                    { return MondTypes.SEQ; }
<YYINITIAL> "return"                 { return MondTypes.RETURN; }
<YYINITIAL> "yield"                  { return MondTypes.YIELD; }
<YYINITIAL> "if"                     { return MondTypes.IF; }
<YYINITIAL> "else"                   { return MondTypes.ELSE; }
<YYINITIAL> "for"                    { return MondTypes.FOR; }
<YYINITIAL> "foreach"                { return MondTypes.FOREACH; }
<YYINITIAL> "in"                     { return MondTypes.IN; }
<YYINITIAL> "while"                  { return MondTypes.WHILE; }
<YYINITIAL> "do"                     { return MondTypes.DO; }
<YYINITIAL> "break"                  { return MondTypes.BREAK; }
<YYINITIAL> "continue"               { return MondTypes.CONTINUE; }
<YYINITIAL> "switch"                 { return MondTypes.SWITCH; }
<YYINITIAL> "case"                   { return MondTypes.CASE; }
<YYINITIAL> "default"                { return MondTypes.DEFAULT; }
<YYINITIAL> "debugger"               { return MondTypes.DEBUGGER; }
<YYINITIAL> "__declare_globals"      { return MondTypes.DECLARE_GLOBALS; }
<YYINITIAL> "global"                 { return MondTypes.GLOBAL; }
<YYINITIAL> "undefined"              { return MondTypes.UNDEFINED; }
<YYINITIAL> "null"                   { return MondTypes.NULL; }
<YYINITIAL> "true"                   { return MondTypes.TRUE; }
<YYINITIAL> "false"                  { return MondTypes.FALSE; }
<YYINITIAL> "NaN"                    { return MondTypes.NAN; }
<YYINITIAL> "Infinity"               { return MondTypes.INFINITY; }
<YYINITIAL> "import"                 { return MondTypes.IMPORT; }
<YYINITIAL> "from"                   { return MondTypes.FROM; }
<YYINITIAL> "export"                 { return MondTypes.EXPORT; }

<YYINITIAL> {BACKTICK_IDENTIFIER}    { return MondTypes.BACKTICK_IDENTIFIER; }
<YYINITIAL> {IDENTIFIER}             { return MondTypes.IDENTIFIER; }
<YYINITIAL> {NUMBER}                 { return MondTypes.NUMBER; }
<YYINITIAL> {STRING}                 { return MondTypes.STRING; }

<YYINITIAL> "..."                    { return MondTypes.ELLIPSIS; }
<YYINITIAL> "**="                    { return MondTypes.STARSTAR_EQ; }
<YYINITIAL> "<<="                    { return MondTypes.SHL_EQ; }
<YYINITIAL> ">>="                    { return MondTypes.SHR_EQ; }
<YYINITIAL> "=="                     { return MondTypes.EQ; }
<YYINITIAL> "!="                     { return MondTypes.NE; }
<YYINITIAL> "<="                     { return MondTypes.LE; }
<YYINITIAL> ">="                     { return MondTypes.GE; }
<YYINITIAL> "<<"                     { return MondTypes.SHL; }
<YYINITIAL> ">>"                     { return MondTypes.SHR; }
<YYINITIAL> "&&"                     { return MondTypes.AND; }
<YYINITIAL> "||"                     { return MondTypes.OR; }
<YYINITIAL> "++"                     { return MondTypes.PLUS_PLUS; }
<YYINITIAL> "--"                     { return MondTypes.MINUS_MINUS; }
<YYINITIAL> "**"                     { return MondTypes.STARSTAR; }
<YYINITIAL> "+="                     { return MondTypes.PLUS_EQ; }
<YYINITIAL> "-="                     { return MondTypes.MINUS_EQ; }
<YYINITIAL> "*="                     { return MondTypes.STAR_EQ; }
<YYINITIAL> "/="                     { return MondTypes.SLASH_EQ; }
<YYINITIAL> "%="                     { return MondTypes.PERCENT_EQ; }
<YYINITIAL> "&="                     { return MondTypes.AMP_EQ; }
<YYINITIAL> "|="                     { return MondTypes.PIPE_EQ; }
<YYINITIAL> "^="                     { return MondTypes.CARET_EQ; }
<YYINITIAL> "->"                     { return MondTypes.ARROW; }
<YYINITIAL> "|>"                     { return MondTypes.PIPE_GT; }
<YYINITIAL> "!in"                    { return MondTypes.NOT_IN; }

<YYINITIAL> "+"                      { return MondTypes.PLUS; }
<YYINITIAL> "-"                      { return MondTypes.MINUS; }
<YYINITIAL> "*"                      { return MondTypes.STAR; }
<YYINITIAL> "/"                      { return MondTypes.SLASH; }
<YYINITIAL> "%"                      { return MondTypes.PERCENT; }
<YYINITIAL> "~"                      { return MondTypes.TILDE; }
<YYINITIAL> "!"                      { return MondTypes.BANG; }
<YYINITIAL> "&"                      { return MondTypes.AMP; }
<YYINITIAL> "|"                      { return MondTypes.PIPE; }
<YYINITIAL> "^"                      { return MondTypes.CARET; }
<YYINITIAL> "<"                      { return MondTypes.LT; }
<YYINITIAL> ">"                      { return MondTypes.GT; }
<YYINITIAL> "="                      { return MondTypes.ASSIGN; }
<YYINITIAL> "?"                      { return MondTypes.QUESTION; }
<YYINITIAL> ":"                      { return MondTypes.COLON; }
<YYINITIAL> ";"                      { return MondTypes.SEMICOLON; }
<YYINITIAL> ","                      { return MondTypes.COMMA; }
<YYINITIAL> "."                      { return MondTypes.DOT; }
<YYINITIAL> "("                      { return MondTypes.LPAREN; }
<YYINITIAL> ")"                      { return MondTypes.RPAREN; }
<YYINITIAL> "{"                      { return MondTypes.LBRACE; }
<YYINITIAL> "}"                      { return MondTypes.RBRACE; }
<YYINITIAL> "["                      { return MondTypes.LBRACKET; }
<YYINITIAL> "]"                      { return MondTypes.RBRACKET; }
<YYINITIAL> "@"                      { return MondTypes.AT; }
<YYINITIAL> {UDO_OP}                 { return MondTypes.UDO_OP; }

<YYINITIAL> [^]                      { return TokenType.BAD_CHARACTER; }
