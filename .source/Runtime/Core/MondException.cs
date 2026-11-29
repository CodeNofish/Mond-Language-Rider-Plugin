using System;

namespace Fishwork.Mond;

/// <summary>
/// Mond 脚本运行时与编译期异常的公共基类，宿主代码可用它统一捕获脚本相关错误。
/// 构造函数仅对程序集内部开放，外部通常捕获而非主动创建。
/// </summary>
public class MondException : Exception {
  /// <summary>
  /// 以错误消息构造异常。
  /// </summary>
  internal MondException(string message)
    : base(message) { }

  /// <summary>
  /// 以错误消息和内部异常构造异常，便于保留底层序列化或绑定调用的错误现场。
  /// </summary>
  internal MondException(string message, Exception innerException)
    : base(message, innerException) { }
}
