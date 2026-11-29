`global` 对象存储对在同一状态（state）中运行的所有脚本都可见的值。应限制使用全局变量以避免冲突。


```
// script1.mnd
global.add = fun (x, y) -> x + y;
```

```
// script2.mnd
return global.add(10, 5);
```
