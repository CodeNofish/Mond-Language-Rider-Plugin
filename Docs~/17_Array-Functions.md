`array` 值定义了以下函数。
* [add](#add)
* [clear](#clear)
* [contains](#contains)
* [indexOf](#indexof)
* [insert](#insert)
* [lastIndexOf](#lastindexof)
* [remove](#remove)
* [removeAt](#removeat)
* [sort](#sort)
* [sortDescending](#sortdescending)
* [length](#length)
* [getEnumerator](#getenumerator)

### add
`add(item)`

将项添加到数组末尾。

### clear
`clear()`

移除数组中的所有项。

### contains
`contains(item): bool`

如果数组包含该项，则返回 true。

### indexOf
`indexOf(item): number`

返回该项在数组中首次出现的索引，如果未找到则返回 -1。

### insert
`insert(index: number, item)`

在给定索引处将项插入数组。

### lastIndexOf
`lastIndexOf(item): number`

返回该项在数组中最后一次出现的索引，如果未找到则返回 -1。

### remove
`remove(item): bool`

移除该项在数组中首次出现的位置。如果移除了项，则返回 `true`。

### removeAt
`removeAt(index: number)`

移除数组中给定索引处的项。

### sort
`sort()`

`sort(index: number, count: number)`

就地对数组内容按升序排序。

### sortDescending
`sortDescending()`

`sortDescending(index: number, count: number)`

就地对数组内容按降序排序。

### length
`length(): number`

返回数组中的项数。

### getEnumerator
`getEnumerator(): object`

返回一个枚举器，用于遍历数组中的值。
