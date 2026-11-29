using System;
using JetBrains.Annotations;

namespace Fishwork.Mond;

/// <summary>
/// 脚本执行期异常，除宿主错误消息外还可携带 Mond 虚拟机生成的脚本调用堆栈。
/// 日志打印 Message 时会自动附加上脚本堆栈，便于定位是哪段游戏逻辑脚本出错。
/// </summary>
public class MondRuntimeException : MondException {
  /// <summary>
  /// 虚拟机捕获时填入的脚本侧堆栈文本；仅程序集内部可写。
  /// </summary>
  public string MondStackTrace { get; internal set; }

  /// <summary>
  /// 在存在脚本堆栈时将其拼接到基础错误消息之后，供日志与编辑器统一展示。
  /// </summary>
  public override string Message {
    get {
      // 无脚本堆栈时保持与基础异常一致，避免产生多余的空行
      if (string.IsNullOrWhiteSpace(MondStackTrace))
        return base.Message;

      return base.Message + Environment.NewLine + MondStackTrace;
    }
  }

  /// <summary>
  /// 以错误消息构造运行时异常。
  /// </summary>
  public MondRuntimeException(string message)
    : base(message) { }

  /// <summary>
  /// 以错误消息和内部异常构造运行时异常。
  /// </summary>
  public MondRuntimeException(string message, Exception innerException)
    : base(message, innerException) { }

  /// <summary>
  /// 以格式化字符串构造异常，适合在脚本绑定代码中拼接上下文信息。
  /// </summary>
  /// <param name="format">错误消息格式串。</param>
  /// <param name="args">格式串参数。</param>
  [StringFormatMethod("format")]
  public MondRuntimeException(string format, params object[] args)
    : base(string.Format(format, args)) { }
}
