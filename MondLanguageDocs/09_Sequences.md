序列（或[生成器](http://en.wikipedia.org/wiki/Generator_(computer_programming))）是特殊函数，可以向调用代码返回任意数量的结果（甚至是无限个！）。它们的定义方式与[[functions|06_Functions]]类似，但不支持表达式语法 (`(a, b) -> a + b`)。

```
seq oneToTen() {
    for (var i = 1; i <= 10; i++)
        yield i;
}
```

可以使用 `yield <value>` 从序列返回值。可以使用 `return` 终止序列。

### 迭代
序列可以与[[<code>foreach</code> 循环|05_Loops#foreach]]一起使用，也可以通过手动调用序列定义的函数来使用。以下两种写法是等价的：

```
foreach (var i in oneToTen()) {
    print(i);
}
```

```
var e = oneToTen().getEnumerator();
var i;
while (e.moveNext()) {
    i = e.current;

    print(i);
}
e.dispose();
```

### 管道操作
序列操作可以通过将一个操作的结果传递给另一个操作来组合。通常这需要像这样编写表达式：
```
toArray(where(range(0, 1000), x -> x % 5 == 0));
```
但这样很快就会变得混乱。管道运算符 (`|>`) 解决了这个问题。它接受左侧的表达式并将其插入右侧的函数调用中，因此我们可以这样写：
```
range(0, 1000) |> where(x -> x % 5 == 0) |> toArray();
```
