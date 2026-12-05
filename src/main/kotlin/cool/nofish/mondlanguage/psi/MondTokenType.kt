package cool.nofish.mondlanguage.psi

import com.intellij.psi.tree.IElementType
import cool.nofish.mondlanguage.MondLanguage
import org.jetbrains.annotations.NonNls
import org.jetbrains.annotations.NotNull

class MondTokenType(@NotNull @NonNls debugName: String) : IElementType(debugName, MondLanguage.INSTANCE)
