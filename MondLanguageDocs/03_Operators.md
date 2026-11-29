以下按优先级顺序列出了可用运算符：

| 类别 | 运算符 |
| --- | --- |
| 后缀 | [<code>x.y</code>、<code>x[y]</code>](#索引)、`x(y)`、`x++`、`x--`、[<code>x[y:z:w]</code>](08_Slicing.md) |
| 前缀 | `-x`、`!x`、`++x`、`--x`、`~x`、[<code>...x</code>](06_Functions.md#打包与解包)、[一元 UDO](06_Functions.md#用户自定义运算符) |
| 乘法 | `*`、`/`、`%`、`**` |
| 加法 | `+`、`-` |
| 位移 | <code>&lt;&lt;</code>、<code>&gt;&gt;</code> |
| 按位与 | `&` |
| 按位异或 | `^` |
| 按位或 | <code>&#124;</code> |
| 关系 | [<code>&gt;</code>、<code>&gt;=</code>、<code>&lt;</code>、<code>&lt;=</code>](#关系运算)、`in`、`!in`、[中缀 UDO](06_Functions.md#用户自定义运算符) |
| 相等性 | [<code>==</code>、<code>!=</code>](#相等性) |
| 条件与 | [<code>&&</code>](#条件与或) |
| 条件或 | [<code>&#124;&#124;</code>](#条件与或) |
| 三元 | [<code>?:</code>](04_Conditionals.md#三元运算符) |
| 赋值 | [<code>=</code>、<code>+=</code>、<code>-=</code>、<code>*=</code>、<code>/=</code>、<code>%=</code>、<code>**=</code>、<code>&=</code>、<code>&#124;=</code>、<code>^=</code>、<code>&lt;&lt;=</code>、<code>&gt;&gt;=</code>](#赋值运算符)、[<code>&#124;></code>](09_Sequences.md#管道操作) |

### 索引
索引用于访问另一个值中包含的值或其 [[prototype|13_Prototypes]]。用数字索引 `array` 值会访问指定索引处的元素，负索引从最后一个值开始倒数。

### 相等性
相等运算符（`==`、`!=`）遵循以下规则：

1. 如果定义了 `__eq` [[metamethod|20_Metamethods]]，`object` 将使用它进行比较。
2. 不同类型的值永远不会相等。
3. 相同值的 `number` 和 `string` 类型始终相等。
4. `object`、`array` 和 `function` 类型只有在引用同一实例时才相等，而不是值相等。
5. `true`、`false`、`null` 和 `undefined` 只与自身相等。

### 关系运算
关系运算符（`>`、`>=`、`<`、`<=`）只能用于 `number` 和 `string` 值。用于 `string` 值时，结果可用于确定排序顺序。

`__eq` 和 `__gt` 元方法允许在 `object` 值上使用关系运算符。

### 条件与或
条件与/或运算符（`&&`、`||`）用于测试[[值是否求值为 <code>true</code>|04_Conditionals#求值]]。运算结果是最后一个被求值的值，它不一定是 `true` 或 `false`。

`&&` 要求两个值都求值为 `true`，而 `||` 只要求其中一个值求值为 `true`。

两个运算符都支持[短路求值](http://en.wikipedia.org/wiki/Short-circuit_evaluation)。这意味着如果左侧求值为 `false`，则不会计算 `&&` 的右侧；如果左侧求值为 `true`，则不会计算 `||` 的右侧。

这种行为有多种用途，例如提供默认值：
```
fun square(num) {
    num = num || 100;
    return num * num;
}

var a = square(10); // 100
var b = square();   // 10000
```

### 赋值运算符
赋值运算符的左侧必须是以下之一：变量名、`x.y` 表达式或 `x[y]` 表达式。右侧必须包含一个值，该值将存储到左侧给定的位置。

大多数运算都提供了组合赋值运算符。这些运算符会修改现有值，而不是覆盖它。例如，`x = x + 5` 可以写成 `x += 5`。
