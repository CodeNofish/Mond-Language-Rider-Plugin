切片是可以对 `array` 和 `string` 值执行的操作，用于取出值的一个子集。

```js
var values = [ 1, 1, 2, 3, 5, 8, 13, 21 ];

var slice1 = values[1:6];
printLn(slice1.serialize()); // => [ 1, 2, 3, 5, 8, 13 ]

var slice2 = values[1:6:2];
printLn(slice2.serialize()); // => [ 1, 3, 8 ]
```

切片接受三个参数：起始索引、结束索引和步长值。负索引会从最后一个值开始倒数。

所有参数都是可选的：
* 起始索引默认为 `0`。
* 结束索引默认为最后一个索引。
* 当起始索引小于结束索引时，步长值为 `1`，否则为 `-1`。

通过实现 `__slice` [[metamethod|20_Metamethods]]，可以为 `object` 值启用切片。
