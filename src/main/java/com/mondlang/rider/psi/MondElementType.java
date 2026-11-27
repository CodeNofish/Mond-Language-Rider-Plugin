package com.mondlang.rider.psi;

import com.intellij.psi.tree.IElementType;
import com.mondlang.rider.MondLanguage;
import org.jetbrains.annotations.NonNls;
import org.jetbrains.annotations.NotNull;

public class MondElementType extends IElementType {
    public MondElementType(@NotNull @NonNls String debugName) {
        super(debugName, MondLanguage.INSTANCE);
    }
}
