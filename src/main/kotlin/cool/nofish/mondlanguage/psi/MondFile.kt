package cool.nofish.mondlanguage.psi

import com.intellij.extapi.psi.PsiFileBase
import com.intellij.openapi.fileTypes.FileType
import com.intellij.psi.FileViewProvider
import cool.nofish.mondlanguage.MondFileType
import cool.nofish.mondlanguage.MondLanguage
import org.jetbrains.annotations.NotNull

class MondFile(@NotNull viewProvider: FileViewProvider) : PsiFileBase(viewProvider, MondLanguage.INSTANCE) {

    @NotNull
    override fun getFileType(): FileType = MondFileType.INSTANCE

    override fun toString(): String = "Mond file"
}
