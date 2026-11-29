`object` 值定义了以下函数。
* [add](#add)
* [clear](#clear)
* [containsKey](#containskey)
* [containsValue](#containsvalue)
* [get](#get)
* [remove](#remove)
* [length](#length)
* [getEnumerator](#getenumerator)
* [setPrototype](#setprototype)
* [lock](#lock)
* [setPrototypeAndLock](#setprototypeandlock)

### add
`add(key, value)`

在对象中添加或覆盖一个键值对。

### clear
`clear()`

移除对象中的所有值。

### containsKey
`containsKey(key): bool`

如果对象包含给定键，则返回 `true`。

### containsValue
`containsValue(value): bool`

如果对象包含给定值，则返回 `true`。

### get
`get(key): any`

返回给定键对应的值，如果未找到则返回 `undefined`。

### remove
`remove(key): bool`

从对象中移除一个键。如果找到并移除了该键，则返回 `true`。

### length
`length(): number`

返回对象中定义的键值对数量。不包括从原型继承的值。

### getEnumerator
`getEnumerator(): object`

返回一个枚举器，用于遍历对象中定义的值。值将以键值对对象的形式返回：`{ key: 'age', value: 12 }`

### setPrototype
`setPrototype(value: any): object`

设置对象的[[原型|13_Prototypes]]。`value` 应为 `object`、`null` 或 `undefined`。`null` 会移除原型，而 `undefined` 会恢复默认原型。

### lock
`lock(): object`

锁定对象，防止进一步修改。

### setPrototypeAndLock
`setPrototypeAndLock(value: any): object`

设置对象的原型并锁定对象。
