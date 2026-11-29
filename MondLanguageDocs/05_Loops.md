* [while](#while)
* [do-while](#do-while)
* [for](#for)
* [foreach](#foreach)

所有循环都支持 `continue` 和 `break` 语句。`continue` 会跳到下一次迭代，而 `break` 会终止循环。

### while
```
var i = 1;
while (i <= 10) {
    print(i++);
}
```

### do-while
```
var i = 1;
do {
    print(i++);
} while (i <= 10);
```

### for
```
for (var i = 1; i <= 10; i++) {
    print(i);
}
```

### foreach
`foreach` 循环用于遍历[[sequences|09_Sequences]]。

```
seq oneToTen() {
    for (var i = 1; i <= 10; i++)
        yield i;
}

foreach (var i in oneToTen()) {
    print(i);
}
```
