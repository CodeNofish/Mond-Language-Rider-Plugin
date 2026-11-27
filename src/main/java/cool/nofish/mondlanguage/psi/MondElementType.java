package cool.nofish.mondlanguage.psi;

import com.intellij.psi.tree.IElementType;
import cool.nofish.mondlanguage.MondLanguage;
import org.jetbrains.annotations.NonNls;
import org.jetbrains.annotations.NotNull;

public class MondElementType extends IElementType {
    public MondElementType(@NotNull @NonNls String debugName) {
        super(debugName, MondLanguage.INSTANCE);
    }
}
