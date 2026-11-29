using System.Collections.Generic;
using System.IO;
using System.Linq;
using Fishwork.Mond.Libraries.Core;

namespace Fishwork.Mond.Libraries;

/// <summary>
/// Contains the basic libraries that should be supported everywhere. This
/// includes the <c>error</c>, <c>try</c>, <c>require</c>, <c>proxyCreate</c>,
/// and parse functions, the <c>Char</c> and <c>Math</c> modules, and the
/// <c>Random</c> class.
/// 中文概述：脚本语言最基础的能力集合，错误/模块加载/字符/数学/随机/运算符/解析/代理均由此装配。
/// 宿主即使不提供任何游戏专用库，也应加载该集合以保证语法与内建函数可用。
/// </summary>
public class CoreLibraries : IMondLibraryCollection {
  /// <summary>
  /// 创建所有核心库：错误处理、模块加载、字符、数学、随机、运算符、解析与代理。
  /// </summary>
  /// <param name="state">即将加载这些库的脚本状态。</param>
  /// <returns>核心库序列。</returns>
  public IEnumerable<IMondLibrary> Create(MondState state) {
    yield return new ErrorLibrary();
    yield return new RequireLibrary();
    yield return new CharLibrary();
    yield return new MathLibrary();
    yield return new RandomLibrary();
    yield return new OperatorLibrary();
    yield return new ParseLibrary();
    yield return new ProxyLibrary();
  }
}

/// <summary>
/// Library containing the <c>error</c> and <c>try</c> functions.
/// 中文概述：错误处理库的薄封装，注册 error/try 供脚本抛出异常和捕获运行时错误。
/// </summary>
public class ErrorLibrary : IMondLibrary {
  /// <summary>
  /// 返回 ErrorModule 暴露的错误处理函数定义。
  /// </summary>
  /// <param name="state">目标脚本状态。</param>
  /// <returns>error/try 的全局定义。</returns>
  public IEnumerable<KeyValuePair<string, MondValue>> GetDefinitions(MondState state) {
    return new ErrorModule.Library().GetDefinitions(state);
  }
}

/// <summary>
/// Library containing the <c>require</c> function.
/// 中文概述：模块加载库的配置载体，决定如何解析模块路径、读取源码并参与缓存，是脚本 require 的宿主扩展点。
/// </summary>
public class RequireLibrary : IMondLibrary {
  /// <summary>
  /// 把模块名与搜索目录解析为加载器可识别的唯一名称，通常返回绝对路径作为缓存键。
  /// </summary>
  public delegate string ModuleResolver(string name, IEnumerable<string> searchDirectories);
  /// <summary>
  /// 根据解析后的名称读取模块源码。
  /// </summary>
  public delegate string ModuleLoader(string resolvedName);

  /// <summary>
  /// The options to use when compiling modules. <c>FirstLineNumber</c> will be set to its proper value.
  /// 中文说明：模块编译选项，通常只需按需调整调试信息或预处理器定义。
  /// </summary>
  public MondCompilerOptions Options { get; set; }

  /// <summary>
  /// The definition string from <c>MondLibraryManager</c>. This shouldn't need to be changed.
  /// 中文说明：宿主注入的全局变量声明，由管理器在加载时自动写入。
  /// </summary>
  public string Definitions { get; set; }

  /// <summary>
  /// Directories that the <c>ModuleLoader</c> should search.
  /// 中文说明：模块查找的候选目录列表，默认为当前工作目录。
  /// </summary>
  public IReadOnlyList<string> SearchDirectories { get; set; }

  /// <summary>
  /// Includes the current script's directory in search directories.
  /// 中文说明：开启后优先从调用 require 的脚本所在目录查找，便于脚本携带私有模块。
  /// </summary>
  public bool SearchBesideScript { get; set; }

  /// <summary>
  /// The function used to resolve a module into a name the loader can load.
  /// Modules will be cached based on their resolved names.
  /// For example, this may turn a relative path into an absolute path.
  /// 中文说明：解析结果同时作为模块缓存键，必须为同一模块返回稳定名称。
  /// </summary>
  public ModuleResolver Resolver { get; set; }

  /// <summary>
  /// The function used to load a module using its resolved name.
  /// 中文说明：默认从文件系统读取文本，可替换为从资源包或内存加载脚本。
  /// </summary>
  public ModuleLoader Loader { get; set; }

  /// <summary>
  /// 初始化默认模块加载策略：搜索当前目录及脚本旁目录，自动补全 .mnd 后缀，
  /// 并把解析出的绝对路径作为模块缓存键。
  /// </summary>
  public RequireLibrary() {
    Definitions = "\n";
    SearchDirectories = new[] { "." };
    SearchBesideScript = true;

    Resolver = (name, searchDirectories) => {
      // 在有效搜索目录中寻找第一个存在的模块文件。
      var foundModule = searchDirectories
        .Where(p => p != null)
        .SelectMany(p => AppendExtension(p, name))
        .FirstOrDefault(File.Exists);

      if (foundModule == null)
        throw new MondRuntimeException("require: module could not be found: {0}", name);

      // 统一返回绝对路径，确保相对路径写法不会造成重复缓存。
      return Path.GetFullPath(foundModule);
    };

    // 默认从磁盘读取源文件；宿主可替换以加载打包资源。
    Loader = File.ReadAllText;

    return;

    static IEnumerable<string> AppendExtension(string path, string name) {
      yield return Path.Combine(path, name);

      bool endWithMnd = name.EndsWith(".mnd");
      bool endWithMond = name.EndsWith(".mond");

      // 原名称未带 .mnd 时再尝试一次带后缀的路径。
      if (!endWithMond && !endWithMnd) yield return Path.Combine(path, name + ".mnd");
    }
  }

  /// <summary>
  /// 构造 require 模块绑定并注册其全局函数。
  /// </summary>
  /// <param name="state">目标脚本状态。</param>
  /// <returns>require 的全局定义。</returns>
  public IEnumerable<KeyValuePair<string, MondValue>> GetDefinitions(MondState state) {
    var library = new RequireModule.Library(new RequireModule(this));
    foreach (var t in library.GetDefinitions(state)) yield return t;
  }
}

/// <summary>
/// Library containing the <c>Char</c> module.
/// 中文概述：字符处理库的薄封装，注册 Char 模块供脚本做字符分类与转换。
/// </summary>
public class CharLibrary : IMondLibrary {
  /// <summary>
  /// 返回 CharModule 暴露的全局定义。
  /// </summary>
  /// <param name="state">目标脚本状态。</param>
  /// <returns>字符函数的名称与值集合。</returns>
  public IEnumerable<KeyValuePair<string, MondValue>> GetDefinitions(MondState state) {
    return new CharModule.Library().GetDefinitions(state);
  }
}

/// <summary>
/// Library containing the <c>Math</c> module.
/// 中文概述：数学库的薄封装，注册 Math 模块的常量与函数供脚本计算使用。
/// </summary>
public class MathLibrary : IMondLibrary {
  /// <summary>
  /// 返回 MathModule 暴露的全局定义。
  /// </summary>
  /// <param name="state">目标脚本状态。</param>
  /// <returns>数学常量与函数的名称与值集合。</returns>
  public IEnumerable<KeyValuePair<string, MondValue>> GetDefinitions(MondState state) {
    return new MathModule.Library().GetDefinitions(state);
  }
}

/// <summary>
/// Library containing the built-in operators.
/// 中文概述：内建运算符库的薄封装，把运算符相关函数注册到脚本全局。
/// </summary>
public class OperatorLibrary : IMondLibrary {
  /// <summary>
  /// 返回 OperatorModule 暴露的全局定义。
  /// </summary>
  /// <param name="state">目标脚本状态。</param>
  /// <returns>运算符函数的名称与值集合。</returns>
  public IEnumerable<KeyValuePair<string, MondValue>> GetDefinitions(MondState state) {
    return new OperatorModule.Library().GetDefinitions(state);
  }
}

/// <summary>
/// Library containing the built-in parse functions.
/// 中文概述：解析库的薄封装，注册脚本侧解析函数，便于运行时处理字符串形式的数据或代码。
/// </summary>
public class ParseLibrary : IMondLibrary {
  /// <summary>
  /// 返回 ParseModule 暴露的全局定义。
  /// </summary>
  /// <param name="state">目标脚本状态。</param>
  /// <returns>解析函数的名称与值集合。</returns>
  public IEnumerable<KeyValuePair<string, MondValue>> GetDefinitions(MondState state) {
    return new ParseModule.Library().GetDefinitions(state);
  }
}

/// <summary>
/// Library containing the <c>proxyCreate</c> function.
/// 中文概述：代理库的薄封装，注册 proxyCreate 供脚本创建转发调用的代理对象。
/// </summary>
public class ProxyLibrary : IMondLibrary {
  /// <summary>
  /// 返回 ProxyModule 暴露的全局定义。
  /// </summary>
  /// <param name="state">目标脚本状态。</param>
  /// <returns>代理函数的名称与值集合。</returns>
  public IEnumerable<KeyValuePair<string, MondValue>> GetDefinitions(MondState state) {
    return new ProxyModule.Library().GetDefinitions(state);
  }
}

/// <summary>
/// Library containing the <c>Random</c> class.
/// 中文概述：随机数库的薄封装，注册 Random 类供脚本生成随机数或随机选择元素。
/// </summary>
public class RandomLibrary : IMondLibrary {
  /// <summary>
  /// 返回 RandomClass 暴露的全局定义。
  /// </summary>
  /// <param name="state">目标脚本状态。</param>
  /// <returns>Random 类的名称与值集合。</returns>
  public IEnumerable<KeyValuePair<string, MondValue>> GetDefinitions(MondState state) {
    return new RandomClass.Library().GetDefinitions(state);
  }
}
