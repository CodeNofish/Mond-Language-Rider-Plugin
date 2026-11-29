代码可以拆分成多个文件（模块），以便更好地组织和复用。使用模块必须包含 [[Require|21_Require-Library]] 核心库。请注意，模块也可以从非文件系统来源加载，具体参见[[配置 Require 库|21_Require-Library#配置]]。

文件 `main.mnd`：
```
from Constants import { maxValue };
import Util;

const value = Util.clamp(100, 0, pi);
```

文件 `Util.mnd`：
```
export fun clamp(value, min, max) {
  if (value < min) return min;
  if (value > max) return max;
  return value;
}
```

文件 `Constants.mnd`：
```
export const pi = 3.14159; // ...
```

也可以通过使用字符串字面量代替模块名来指定完整文件名（包括相对路径）。
