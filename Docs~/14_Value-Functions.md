所有值都定义了以下函数。
* [getType](#gettype)
* [toString](#tostring)
* [serialize](#serialize)
* [getPrototype](#getprototype)

### getType
`getType(): string`

以字符串形式返回值的[[类型|12_Types]]。

### toString
`toString(): string`

将值转换为字符串。如果可用，将使用 `__string` [[元方法|20_Metamethods]]。

### serialize
`serialize(): string`

将值序列化为类似 JSON 的 `string`。如果可用，将使用 `__serialize` [[元方法|20_Metamethods]]。

### getPrototype
`getPrototype(): any`

返回值的[[原型|13_Prototypes]]。
