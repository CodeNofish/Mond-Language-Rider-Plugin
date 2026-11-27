`string` 值定义了以下函数。
* [charAt](#charat)
* [charCodeAt](#charcodeat)
* [contains](#contains)
* [endsWith](#endswith)
* [indexOf](#indexof)
* [insert](#insert)
* [lastIndexOf](#lastindexof)
* [normalize](#normalize)
* [replace](#replace)
* [split](#split)
* [startsWith](#startswith)
* [substring](#substring)
* [toUpper](#toupper)
* [toLower](#tolower)
* [trim](#trim)
* [length](#length)
* [format](#format)
* [getEnumerator](#getenumerator)

### charAt
`charAt(index: number): string`

返回字符串中指定索引处的字符。

### charCodeAt
`charCodeAt(index: number): number`

返回字符串中指定索引处的字符编码。

### contains
`contains(value: string): bool`

如果字符串中出现该值，则返回 true。

### endsWith
`endsWith(value: string): bool`

如果字符串以该值结尾，则返回 true。

### indexOf
`indexOf(value: string): number`

返回值在字符串中首次出现的索引，如果未找到则返回 -1。

### insert
`insert(index: number, value: string): string`

返回一个新字符串，在给定索引处插入该值。

### lastIndexOf
`lastIndexOf(value: string): number`

返回值在字符串中最后一次出现的索引，如果未找到则返回 -1。

### normalize
`normalize(): string`

返回字符串的 Unicode 规范化形式 C 的新实例。

### replace
`replace(oldValue: string, newValue: string): string`

返回一个新字符串，其中旧值的所有出现都被新值替换。

### split
`split(separator: string): array`

在分隔符每次出现处拆分字符串，并返回字符串数组。

### startsWith
`startsWith(value: string): bool`

如果字符串以该值开头，则返回 true。

### substring
`substring(startIndex: number)`

返回从给定索引开始的部分字符串，如果起始索引无效则返回空字符串。

`substring(startIndex: number, length: number): string`

返回从给定索引开始、最大长度的部分字符串。如果范围无效，则返回空字符串。

### toUpper
`toUpper(): string`

返回一个新字符串，其中所有字符都转换为大写。

### toLower
`toLower(): string`

返回一个新字符串，其中所有字符都转换为小写。

### trim
`trim(): string`

返回一个新字符串，其中移除了开头和结尾的空白字符。

### length
`length(): number`

返回字符串中的字符数。

### format
`format(...args: any): string`

使用 [`string.Format`](https://msdn.microsoft.com/en-us/library/b1csw23d(v=vs.110).aspx) 格式化字符串。

### getEnumerator
`getEnumerator(): object`

返回一个枚举器，用于遍历字符串中的字符。值将以长度为 1 的字符串形式返回。
