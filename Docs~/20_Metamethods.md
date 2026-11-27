元方法是在对对象执行操作时调用的函数。它们用于实现[运算符重载](http://en.wikipedia.org/wiki/Operator_overloading)，但不能覆盖默认行为。

元方法始终在操作的 `x` 值上调用，并将所有相关值传递给处理程序（表中的 `x`、`y`、`z`、`w`）。

[[Proxy|22_Proxy-Library]] 对象也可能很有用，因为它们允许拦截对对象值的读取和写入。

### 用法
可以通过将特殊索引设置为要调用的函数来为对象设置元方法。
```
const endl = {};
const cout = {
    __lshift: fun (left, right) {
        if (right == endl)
            printLn();
        else
            print(right);
            
        return left;
    }
};

cout << "hello " << "world" << endl;
```

### 元方法列表
| 名称 | 运算 | 调用时机 |
|----------------|-----------------------|----------------|
| `__call`       | `x(...y)`             | 尝试调用该对象时 |
| `__eq`         | `x == y`              | 检查该对象是否等于另一个值时，`!=` 会取反该结果 |
| `__gt`         | `x > y`               |  |
| `__gte`        | `x >= y`              |  |
| `__lt`         | `x < y`               |  |
| `__lte`        | `x <= y`              |  |
| `__in`         | `y in x`              | **注意：**在 `x` 上调用 |
| `__add`        | `x + y`               |  |
| `__sub`        | `x - y`               |  |
| `__mul`        | `x * y`               |  |
| `__div`        | `x / y`               |  |
| `__mod`        | `x % y`               |  |
| `__pow`        | `x ** y`              |  |
| `__neg`        | `-x`                  |  |
| `__and`        | `x & y`               |  |
| `__or`         | `x \| y`              |  |
| `__xor`        | `x ^ y`               |  |
| `__lshift`     | `x << y`              |  |
| `__rshift`     | `x >> y`              |  |
| `__not`        | `~x`                  |  |
| `__slice`      | `x[y:z:w]`            | `y`、`z` 和 `w` 缺失的值将是 `undefined` |
| `__number`     | 不适用                 | 将对象隐式转换为数字（传入 `x`） |
| `__bool`       | 不适用                 | 将对象隐式转换为 bool（传入 `x`） |
| `__string`     | 不适用                 | 将对象隐式或显式转换为字符串（传入 `x`） |
| `__serialize`  | 不适用                 | 对象正在被序列化，不需要返回字符串（传入 `x`） |
| `__hash`       | 不适用                 | 对象被用作另一个对象中的键 |
