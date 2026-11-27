Mond 支持[基于原型](http://en.wikipedia.org/wiki/Prototype-based_programming)的继承，这意味着一个 `object` 可以从另一个 `object` 继承值。这只会影响使用 `x.y` 和 `x[y]` 运算符进行的值查找。

`object` 的原型值可以通过 [<code>Value.getPrototype</code>](14_Value-Functions.md#getprototype) 访问，并且可以通过 [<code>Object.setPrototype</code>](18_Object-Functions.md#setprototype) 修改。

原型可用于实现类似类的[面向对象编程](http://en.wikipedia.org/wiki/Object-oriented_programming)：
```
// 构造函数
fun BaseClass() {
    return {
        getNumber: fun () -> 10,
        add: fun (x, y) -> x + y
    };
}

// 构造函数
fun Class() {
    var base, this = {
        getNumber: fun () -> this.add(base.getNumber(), 5)
    };

    base = BaseClass();
    this.setPrototype(base);

    return this;
}

var instance = Class();
return instance.getNumber();
```
