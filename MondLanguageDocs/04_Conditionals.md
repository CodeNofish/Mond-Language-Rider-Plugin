* [求值](#求值)
* [if](#if)
* [switch](#switch)
* [三元运算符 (<code>?:</code>)](#三元运算符)

### 求值
条件语句基于 `bool` 值进行运算，但其他值可以隐式转换为 `bool` 值。下表展示了转换方式。

| 类型 | 转换结果 |
| --- | --- |
| number | 如果不是 `NaN` 则为 `true` |
| string | `true` |
| object | [[<code>__bool</code>|20_Metamethods]] 的返回值，如果未定义则为 `true` |
| array | `true` |
| null | `false` |
| undefined | `false` |
| function | `true` |

### if
```
for (var i = 0; i <= 5; i++) {
    if (i == 1) {
        print('one');
    } else if (i == 2) {
        print('two');
    } else if (i == 3) {
        print('three');
    } else if (i == 4 || i == 5) {
        print('four or five');
    } else {
        print('something else');
    }
}
```

### switch
`break` 语句可在分支中用于退出 switch 语句。分支之间不允许贯穿（fallthrough），在其他 case 之前会隐式添加 `break`。

```
for (var i = 0; i <= 5; i++) {
    switch (i) {
        case 1:
            print('one');
        case 2:
            print('two');
        case 3:
            print('three');
        case 4:
        case 5:
            print('four or five');
        default:
            print('something else');
    }
}
```

### 三元运算符
三元运算符 (`?:`) 是条件表达式，类似于内联的 `if`..`else` 代码块。三元运算符可以这样使用：
```
var a = 5;
var b = a >= 3 ? 10 : 0;
```
同样的功能也可以这样实现：
```
var a = 5;
var b;
if (a >= 3)
    b = 10;
else
    b = 0;
```
