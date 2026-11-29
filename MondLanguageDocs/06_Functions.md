函数可以通过多种方式定义，这里用它们来创建功能相同的函数：

```
fun add(a, b) {
    return a + b;
}
// 或
fun add(a, b) -> a + b;
```

```
var add = fun (a, b) {
    return a + b;
};
// 或
var add = (a, b) -> {
    return a + b;
};
```

```
var add = fun (a, b) -> a + b;
// 或
var add = (a, b) -> a + b;
```

### 变量捕获
函数可以访问其作用域内可见的所有变量，即使是从其他作用域调用时也是如此（参见[闭包](http://en.wikipedia.org/wiki/Closure_(computer_programming))）。

### 打包与解包
有时函数需要接受可变数量的参数。可以通过在最后一个参数前加上 `...` 来实现。调用函数时，该参数将是一个包含普通参数之后所有值的数组。
```
fun add(a, b, ...nums) {
    var sum = a + b;
    foreach (var n in nums) {
        sum += n;
    }
    return sum;
}

printLn(add(1, 2, 3, 4, 5, 6));
```

调用带有可变数量参数的函数时，可以在参数前加上 `...`。与打包不同，解包可以用于任意（或全部）参数。
```
var setA = [1, 2, 3];
var setB = [4, 5, 6];
printLn(add(...setA, ...setB));
```

### 尾调用
Mond 对具名函数支持基本的[尾调用](http://en.wikipedia.org/wiki/Tail_call)优化。

```
fun loop(i) {
    if (i == 0)
        return 'done';

    return loop(i - 1);
}

printLn(loop(10000));
```

### 用户自定义运算符
函数和序列可以通过将名称改为有效的运算符并用括号括起来，用作自定义运算符：
```
fun (<>)(x, y) -> x != y;
printLn(1 <> 2);
```

这些函数必须在顶层作用域中声明，并且全局存在。

名称不得与内置运算符冲突，并且只能由以下字符的任意组合组成：`. = + - * / % & | ^ ~ < > ! ? @ # $ \`

它们必须有一个或两个参数，并且都不能被打包（`...`）。
