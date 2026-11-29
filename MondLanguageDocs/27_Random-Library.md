## 导出
* [Random](#random)
  * [next](#next)
  * [nextDouble](#nextdouble)

## Random
`Random(): object`

创建一个以当前时间为种子的新随机数生成器实例。

`Random(seed: number): object`

创建一个使用给定种子的新随机数生成器实例。

### next
`next(): number`

返回一个从 0 到 2,147,483,647 的随机整数。

`next(max: number): number`

返回一个从 0 到 `max`-1 的随机整数。

`next(min: number, max: number): number`

返回一个从 `min` 到 `max`-1 的随机整数。

### nextDouble
`nextDouble(): number`

返回一个从 0 到 1 的随机数。
