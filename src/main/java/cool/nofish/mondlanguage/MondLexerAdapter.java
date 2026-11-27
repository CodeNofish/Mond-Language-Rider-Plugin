package cool.nofish.mondlanguage;

import com.intellij.lexer.FlexAdapter;

public class MondLexerAdapter extends FlexAdapter {
    public MondLexerAdapter() {
        super(new MondLexer(null));
    }
}
