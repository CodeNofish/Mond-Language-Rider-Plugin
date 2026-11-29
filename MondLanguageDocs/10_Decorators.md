装饰器是特殊的函数，用于包装其他函数以添加或改变行为。

```
fun deprecated(function, message) {
    var firstCall = true;

    return fun(...args) {
        if (firstCall) {
            printLn("deprecated: " + message);
            firstCall = false;
        }

        return function(...args);
    }
}

@deprecated("example() will be removed in a future version")
fun example() {
    printLn("hello");
}
```

### 用法
装饰器可以应用于任何具名函数或序列。同一个函数可以使用多个装饰器，并按顺序调用。

```
@x
@x.y
@x.y(z)
fun add(a, b) -> a + b;
```

传递给装饰器的第一个参数始终是被装饰的函数。使用多个装饰器时，第二个装饰器会收到第一个装饰器返回的函数，第三个会收到第二个返回的函数，依此类推。
