using System.Collections.Generic;
using System.IO;
using Fishwork.Mond.Libraries.Console;

namespace Fishwork.Mond.Libraries;

/// <summary>
/// Contains all of the console related libraries.
/// 中文概述：控制台库的集合工厂，同时提供输出（print）和输入（readLn）两个模块。
/// </summary>
public class ConsoleLibraries : IMondLibraryCollection {
  /// <summary>
  /// 创建输出库与输入库，输出先注册以便脚本初始化时即可打印日志。
  /// </summary>
  /// <param name="state">即将加载这些库的脚本状态。</param>
  /// <returns>控制台输出/输入库的序列。</returns>
  public IEnumerable<IMondLibrary> Create(MondState state) {
    yield return new ConsoleOutputLibrary();
    yield return new ConsoleInputLibrary();
  }
}

/// <summary>
/// Library containing the <c>print</c> functions.
/// 中文概述：输出库容器，持有可替换的 TextWriter，并把 ConsoleOutput 模块的函数注册到脚本。
/// </summary>
public class ConsoleOutputLibrary : IMondLibrary {
  /// <summary>
  /// 脚本 print/println 的目标写入器；宿主可替换为日志文件或游戏内控制台。
  /// </summary>
  public TextWriter Out { get; set; }

  /// <summary>
  /// 默认写入系统标准输出流。
  /// </summary>
  public ConsoleOutputLibrary() {
    Out = System.Console.Out;
  }

  /// <summary>
  /// 构造输出模块绑定并注册其全局函数。
  /// </summary>
  /// <param name="state">目标脚本状态。</param>
  /// <returns>print/println 的全局定义。</returns>
  public IEnumerable<KeyValuePair<string, MondValue>> GetDefinitions(MondState state) {
    return new ConsoleOutput.Library(new ConsoleOutput(this)).GetDefinitions(state);
  }
}

/// <summary>
/// Library containing the <c>readLn</c> function.
/// 中文概述：输入库容器，持有可替换的 TextReader，并把 ConsoleInput 模块的函数注册到脚本。
/// </summary>
public class ConsoleInputLibrary : IMondLibrary {
  /// <summary>
  /// 脚本 readLn 的读取来源；宿主可替换为内存流以模拟输入。
  /// </summary>
  public TextReader In { get; set; }

  /// <summary>
  /// 默认从系统标准输入流读取。
  /// </summary>
  public ConsoleInputLibrary() {
    In = System.Console.In;
  }

  /// <summary>
  /// 构造输入模块绑定并注册其全局函数。
  /// </summary>
  /// <param name="state">目标脚本状态。</param>
  /// <returns>readLn 的全局定义。</returns>
  public IEnumerable<KeyValuePair<string, MondValue>> GetDefinitions(MondState state) {
    return new ConsoleInput.Library(new ConsoleInput(this)).GetDefinitions(state);
  }
}
