package com.mondlang.rider.psi;

import com.intellij.extapi.psi.PsiFileBase;
import com.intellij.openapi.fileTypes.FileType;
import com.intellij.psi.FileViewProvider;
import com.mondlang.rider.MondFileType;
import com.mondlang.rider.MondLanguage;
import org.jetbrains.annotations.NotNull;

public class MondFile extends PsiFileBase {
    public MondFile(@NotNull FileViewProvider viewProvider) {
        super(viewProvider, MondLanguage.INSTANCE);
    }

    @NotNull
    @Override
    public FileType getFileType() {
        return MondFileType.INSTANCE;
    }

    @Override
    public String toString() {
        return "Mond file";
    }
}
