package cool.nofish.mondlanguage

import com.intellij.lexer.FlexAdapter

class MondLexerAdapter : FlexAdapter(MondLexer(null))
