using System.Runtime.CompilerServices;

// 仅向测试与编辑器程序集开放 internal 成员：便于单测覆盖编译器内部逻辑、编辑器读取运行时状态，
// 不扩大对外 API 面，避免业务模块误依赖内部实现。
[assembly: InternalsVisibleTo("Fishwork.Mond.Tests")]
[assembly: InternalsVisibleTo("Fishwork.Mond.Editor")]
