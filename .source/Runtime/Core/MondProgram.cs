using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using Fishwork.Mond.Compiler;
using Fishwork.Mond.Compiler.Expressions;
using Fishwork.Mond.Debugger;
using Fishwork.Mond.VirtualMachine;

namespace Fishwork.Mond;

/// <summary>
/// 编译后的 Mond 程序：持有字节码、常量池和可选调试信息，可保存为文件供游戏热更新或预加载。
/// 同一个程序可被多次加载执行；入口闭包固定从字节码地址 0 开始运行。
/// </summary>
public sealed class MondProgram {
  // 魔数与版本用于加载时快速识别文件格式，格式变更必须同步提升版本号
  private const uint MagicId = 0xFA57C0DE;
  private const byte FormatVersion = 14;

  internal readonly int[] Bytecode;
  internal readonly MondValue[] Numbers;
  internal readonly MondValue[] Strings;
  /// <summary>
  /// 编译期生成的调试信息；发布包可能为 null，此时不包含脚本源码与行号映射。
  /// </summary>
  public MondDebugInfo DebugInfo { get; }

  /// <summary>
  /// 程序入口闭包，虚拟机通过它启动脚本顶层代码。
  /// </summary>
  public MondValue EntryPoint { get; }

  /// <summary>
  /// 由编译器或字节码加载器构造程序对象，并把数字与字符串常量预先包装为 MondValue。
  /// </summary>
  internal MondProgram(int[] bytecode, IList<double> numbers, IList<string> strings, MondDebugInfo debugInfo = null) {
    Bytecode = bytecode;

    Numbers = new MondValue[numbers.Count];
    for (var i = 0; i < Numbers.Length; i++) Numbers[i] = MondValue.Number(numbers[i]);

    Strings = new MondValue[strings.Count];
    for (var i = 0; i < Strings.Length; i++) Strings[i] = MondValue.String(strings[i]);

    DebugInfo = debugInfo;

    EntryPoint = new MondValue(new Closure(this, 0, []));
  }

  /// <summary>
  /// Writes the compiled Mond program to the specified file.
  /// 用于把热更新脚本预编译为字节码文件，避免玩家设备上重复解析源码。
  /// </summary>
  /// <param name="path">File to write the bytecode to.</param>
  public void SaveBytecode(string path) {
    using (var fs = File.Open(path, FileMode.Create, FileAccess.Write, FileShare.None)) {
      SaveBytecode(fs);
    }
  }

  /// <summary>
  /// Writes the compiled Mond program to the specified stream.
  /// 写入顺序为魔数、版本、常量池、字节码、调试信息；加载端必须按同样顺序解析。
  /// </summary>
  /// <param name="output">Stream to write to.</param>
  public void SaveBytecode(Stream output) {
    var writer = new BinaryWriter(output, Encoding.UTF8);

    writer.Write(MagicId);
    writer.Write(FormatVersion);
    writer.Write(DebugInfo != null);

    writer.Write(Strings.Length);
    foreach (var str in Strings) {
      var buf = Encoding.UTF8.GetBytes(str.ToString());
      writer.Write(buf.Length);
      writer.Write(buf);
    }

    writer.Write(Numbers.Length);
    foreach (var num in Numbers) writer.Write((double)num);

    writer.Write(Bytecode.Length);
    foreach (var data in Bytecode) writer.Write(data);

    if (DebugInfo != null) {
      writer.Write(DebugInfo.FileName ?? "");
      writer.Write(DebugInfo.SourceCode ?? "");

      if (DebugInfo.Functions != null) {
        writer.Write(DebugInfo.Functions.Count);
        foreach (var function in DebugInfo.Functions) {
          writer.Write(function.Address);
          writer.Write(function.Name);
        }
      } else {
        writer.Write(-1);
      }

      if (DebugInfo.Lines != null) {
        writer.Write(DebugInfo.Lines.Count);
        foreach (var line in DebugInfo.Lines) {
          writer.Write(line.Address);
          writer.Write(line.LineNumber);
          writer.Write(line.ColumnNumber);
        }
      } else {
        writer.Write(-1);
      }

      if (DebugInfo.Statements != null) {
        writer.Write(DebugInfo.Statements.Count);
        foreach (var statement in DebugInfo.Statements) {
          writer.Write(statement.Address);
          writer.Write(statement.StartLineNumber);
          writer.Write(statement.StartColumnNumber);
          writer.Write(statement.EndLineNumber);
          writer.Write(statement.EndColumnNumber);
        }
      } else {
        writer.Write(-1);
      }

      if (DebugInfo.Scopes != null) {
        writer.Write(DebugInfo.Scopes.Count);
        foreach (var scope in DebugInfo.Scopes) {
          writer.Write(scope.Id);
          writer.Write(scope.FrameIndex);
          writer.Write(scope.Depth);
          writer.Write(scope.ParentId);
          writer.Write(scope.StartAddress);
          writer.Write(scope.EndAddress);

          writer.Write(scope.Identifiers.Count);
          foreach (var ident in scope.Identifiers) {
            writer.Write(ident.Name);
            writer.Write((byte)ident.Flags);
            writer.Write(ident.Id);
          }
        }
      } else {
        writer.Write(-1);
      }

      writer.Flush();
    }
  }

  /// <summary>
  /// Load a Mond source code from a file and return the compiled program.
  /// 以 UTF-8 读取脚本源码并编译，文件名取自路径，便于异常信息定位。
  /// </summary>
  /// <param name="path">Path to the file.</param>
  /// <param name="options">Compiler options.</param>
  public static MondProgram FromFile(string path, MondCompilerOptions options = null) {
    var source = File.ReadAllText(path, Encoding.UTF8);
    var name = Path.GetFileName(path);
    return Compile(source, name, options);
  }

  /// <summary>
  /// Loads Mond bytecode from the specified file.
  /// 适合加载预编译的游戏脚本，省去运行时词法与语法分析开销。
  /// </summary>
  /// <param name="path">The file to load.</param>
  public static MondProgram LoadBytecode(string path) {
    using var fs = File.Open(path, FileMode.Open, FileAccess.Read, FileShare.Read);
    return LoadBytecode(fs);
  }

  /// <summary>
  /// Loads Mond bytecode from the specified stream.
  /// 校验魔数与版本后还原常量池、字节码和调试信息；版本不匹配时拒绝加载以免虚拟机误执行。
  /// </summary>
  /// <param name="stream">Stream to read from.</param>
  public static MondProgram LoadBytecode(Stream stream) {
    var reader = new BinaryReader(stream, Encoding.UTF8);

    // 魔数不匹配说明不是 Mond 字节码文件
    if (reader.ReadUInt32() != MagicId)
      throw new NotSupportedException("Stream data is not valid Mond bytecode.");

    // 格式版本不一致必须重新编译脚本，旧字节码的结构可能已变化
    byte version;
    if ((version = reader.ReadByte()) != FormatVersion)
      throw new NotSupportedException($"Wrong bytecode version. Expected 0x{FormatVersion:X2}, got 0x{version:X2}.");

    var hasDebugInfo = reader.ReadBoolean();

    var stringCount = reader.ReadInt32();
    var strings = new List<string>(stringCount);
    for (var i = 0; i < stringCount; ++i) {
      var len = reader.ReadInt32();
      var buf = reader.ReadBytes(len);
      var str = Encoding.UTF8.GetString(buf);
      strings.Add(str);
    }

    var numberCount = reader.ReadInt32();
    var numbers = new List<double>(numberCount);
    for (var i = 0; i < numberCount; ++i) numbers.Add(reader.ReadDouble());

    var bytecodeLength = reader.ReadInt32();
    var bytecode = new int[bytecodeLength];
    for (var i = 0; i < bytecodeLength; i++) bytecode[i] = reader.ReadInt32();

    MondDebugInfo debugInfo = null;
    if (hasDebugInfo) {
      var fileName = reader.ReadString();
      var sourceCode = reader.ReadString();

      var functionCount = reader.ReadInt32();
      List<MondDebugInfo.Function> functions = null;

      if (functionCount >= 0) {
        functions = new List<MondDebugInfo.Function>(functionCount);
        for (var i = 0; i < functionCount; ++i) {
          var address = reader.ReadInt32();
          var name = reader.ReadInt32();
          var function = new MondDebugInfo.Function(address, name);
          functions.Add(function);
        }
      }

      var lineCount = reader.ReadInt32();
      List<MondDebugInfo.Position> lines = null;

      if (lineCount >= 0) {
        lines = new List<MondDebugInfo.Position>(lineCount);
        for (var i = 0; i < lineCount; ++i) {
          var address = reader.ReadInt32();
          var lineNumber = reader.ReadInt32();
          var columnNumber = reader.ReadInt32();

          var line = new MondDebugInfo.Position(address, lineNumber, columnNumber);
          lines.Add(line);
        }
      }

      var statementCount = reader.ReadInt32();
      List<MondDebugInfo.Statement> statements = null;

      if (statementCount >= 0) {
        statements = new List<MondDebugInfo.Statement>(statementCount);
        for (var i = 0; i < statementCount; ++i) {
          var address = reader.ReadInt32();
          var startLine = reader.ReadInt32();
          var startColumn = reader.ReadInt32();
          var endLine = reader.ReadInt32();
          var endColumn = reader.ReadInt32();

          var statement = new MondDebugInfo.Statement(address, startLine, startColumn, endLine, endColumn);
          statements.Add(statement);
        }
      }

      var scopeCount = reader.ReadInt32();
      List<MondDebugInfo.Scope> scopes = null;

      if (scopeCount >= 0) {
        scopes = new List<MondDebugInfo.Scope>(scopeCount);
        for (var i = 0; i < scopeCount; ++i) {
          var scopeId = reader.ReadInt32();
          var frameIndex = reader.ReadInt32();
          var depth = reader.ReadInt32();
          var parentId = reader.ReadInt32();
          var startAddress = reader.ReadInt32();
          var endAddress = reader.ReadInt32();

          var identCount = reader.ReadInt32();
          var idents = new List<MondDebugInfo.Identifier>(identCount);
          for (var j = 0; j < identCount; ++j) {
            var name = reader.ReadInt32();
            var flags = (MondDebugInfo.IdentifierFlags)reader.ReadByte();
            var id = reader.ReadInt32();

            idents.Add(new MondDebugInfo.Identifier(name, flags, id));
          }

          scopes.Add(new MondDebugInfo.Scope(scopeId, frameIndex, depth, parentId, startAddress, endAddress, idents));
        }
      }

      debugInfo = new MondDebugInfo(fileName, sourceCode, functions, lines, statements, scopes);
    }

    return new MondProgram(bytecode, numbers, strings, debugInfo);
  }

  /// <summary>
  /// Compile a Mond program from a string.
  /// 脚本热加载主入口；生成的程序可缓存复用，避免每次回调重新编译。
  /// </summary>
  /// <param name="source">Source code to compile</param>
  /// <param name="fileName">Optional file name to use in errors</param>
  /// <param name="options">Compiler options</param>
  public static MondProgram Compile(string source, string fileName = null, MondCompilerOptions options = null) {
    options ??= new MondCompilerOptions();

    var lexer = new Lexer(source, fileName, options);
    var parser = new Parser(lexer);

    return CompileImpl(parser.ParseAll(), options, fileName, source);
  }

  /// <summary>
  /// Compile a Mond program from a stream of characters.
  /// 适用于从网络或资源流逐步读取脚本的场景；仅在 Full 调试级别下保留源文本。
  /// </summary>
  /// <param name="source">Source code to compile</param>
  /// <param name="fileName">Optional file name to use in errors</param>
  /// <param name="options">Compiler options</param>
  public static MondProgram Compile(IEnumerable<char> source, string fileName = null, MondCompilerOptions options = null) {
    options ??= new MondCompilerOptions();

    var needSource = options.DebugInfo == MondDebugInfoLevel.Full;
    var lexer = new Lexer(source, fileName, options, needSource);
    var parser = new Parser(lexer);

    return CompileImpl(parser.ParseAll(), options, fileName, lexer.SourceCode);
  }

  /// <summary>
  /// Compiles statements from an infinite stream of characters.
  /// This should only be useful when implementing REPLs.
  /// 逐条编译输入的语句，供编辑器交互式控制台使用；调用方负责消费枚举并按需停止。
  /// </summary>
  /// <param name="source">Source code to compile</param>
  /// <param name="fileName">Optional file name to use in errors</param>
  /// <param name="options">Compiler options</param>
  public static IEnumerable<MondProgram> CompileStatements(IEnumerable<char> source, string fileName = null, MondCompilerOptions options = null) {
    options ??= new MondCompilerOptions();

    var needSource = options.DebugInfo == MondDebugInfoLevel.Full;
    var lexer = new Lexer(source, fileName, options, needSource);
    var parser = new Parser(lexer);

    while (true) {
      var expression = new BlockExpression(new[] {
        parser.ParseStatement()
      });

      var sourceCode = lexer.SourceCode?.TrimStart('\r', '\n');
      yield return CompileImpl(expression, options, fileName, sourceCode);
    }
  }

  /// <summary>
  /// 把语法树交给表达式编译器生成字节码，统一 Compile 的各个重载入口。
  /// </summary>
  private static MondProgram CompileImpl(Expression expression, MondCompilerOptions options, string fileName, string debugSourceCode) {
    // 每次编译创建独立编译器，避免并发编译共享可变状态
    var compiler = new ExpressionCompiler(options);
    return compiler.Compile(expression, fileName, debugSourceCode);
  }
}
