using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Fishwork.Mond.Compiler.Expressions;
using Fishwork.Mond.Compiler.Visitors;
using Fishwork.Mond.Debugger;

namespace Fishwork.Mond.Compiler;

/// <summary>
/// Mond 脚本的编译入口：把表达式树化简为作用域/函数上下文，生成带调试信息的指令，
/// 再绑定标签、写入紧凑字节码并封装成可直接执行的 MondProgram。
/// </summary>
internal class ExpressionCompiler {
  private readonly List<FunctionContext> _contexts;
  private int _labelIndex;
  private List<Instruction> _instructions;

  /// <summary>
  /// 编译选项，决定根声明是否导出为全局变量以及调试信息级别。
  /// </summary>
  public MondCompilerOptions Options { get; }

  /// <summary>
  /// 数字字面量常量池，编译完成后其 Items 会成为 MondProgram 的 NumberConstants。
  /// </summary>
  public ConstantPool<double> NumberPool { get; }

  /// <summary>
  /// 字符串字面量常量池，编译完成后其 Items 会成为 MondProgram 的 StringConstants。
  /// </summary>
  public ConstantPool<string> StringPool { get; }

  /// <summary>
  /// 匿名函数/序列的编号，用于生成 lambda_N 形式的调试名称。
  /// </summary>
  public int LambdaId;

  /// <summary>
  /// 作用域编号，随化简阶段为每个新作用域分配唯一 Id。
  /// </summary>
  public int ScopeId;

  /// <summary>
  /// 当前作用域嵌套深度，供调试信息记录词法层级。
  /// </summary>
  public int ScopeDepth;

  /// <summary>
  /// 初始化一次编译所需的状态；每个 ExpressionCompiler 实例只服务一次 Compile 调用。
  /// </summary>
  public ExpressionCompiler(MondCompilerOptions options) {
    _contexts = new List<FunctionContext>();
    _labelIndex = 0;

    Options = options;

    NumberPool = new ConstantPool<double>();
    StringPool = new ConstantPool<string>();

    LambdaId = 0;

    ScopeId = 0;
    ScopeDepth = -1;
  }

  /// <summary>
  /// 执行一次完整编译：先化简并确定作用域/捕获关系，再为每个函数生成指令，
  /// 最后补丁标签、写入字节码并按需生成调试信息。
  /// </summary>
  /// <param name="expression">由 Parser 生成的完整表达式树。</param>
  /// <param name="fileName">用于调试与错误消息的文件名，其主名也作为顶层函数名。</param>
  /// <param name="debugSourceCode">可选的原始源码文本，仅在完整调试信息级别写入 MondProgram。</param>
  public MondProgram Compile(Expression expression, string fileName, string debugSourceCode) {
    var simplifyContext = new SimplifyContext(this, null);
    var scope = simplifyContext.PushScope();
    // 化简阶段先确定标识符、作用域和捕获标记，后续指令生成只消费这些信息
    expression = expression.Simplify(simplifyContext);
    simplifyContext.PopScope();

    expression.SetParent(null);

    //using (var printer = new ExpressionPrintVisitor(Console.Out))
    //    expression.Accept(printer);

    var context = new FunctionContext(this, null, null, null);
    RegisterFunction(context);

    context.PushScope(scope);
    context.Function(Path.GetFileNameWithoutExtension(fileName) ?? "");
    context.Position(expression.StartToken); // so address 0 has debug info
    expression.Compile(context);
    context.LoadUndefined();
    context.Return();
    context.PopScope();

    // 标签地址确定后再编码，保证跳转和目标指令使用同一套偏移量
    var length = PatchLabels();
    var bytecode = GenerateBytecode(length);
    var debugInfo = GenerateDebugInfo(expression.Token.FileName, debugSourceCode);

    return new MondProgram(bytecode, NumberPool.Items, StringPool.Items, debugInfo);
  }

  /// <summary>
  /// 按指令顺序累计每条指令的长度，并把结果写回 Offset；标签指令会同时绑定其 Position。
  /// </summary>
  /// <returns>字节码总长度（int 槽位数）。</returns>
  private int PatchLabels() {
    var offset = 0;

    foreach (var instruction in AllInstructions()) {
      instruction.Offset = offset;
      offset += instruction.Length;
    }

    return offset;
  }

  /// <summary>
  /// 将所有函数上下文中的真实指令依次写入 BytecodeWriter；标签和调试伪指令不占用字节码。
  /// DEBUG 构建下额外校验写指针与补丁后的偏移一致。
  /// </summary>
  private int[] GenerateBytecode(int bytecodeLength) {
    var writer = new BytecodeWriter(bytecodeLength);

    foreach (var instruction in AllInstructions()) {
#if DEBUG
      //instruction.Print();

      if (instruction.Offset != writer.Offset)
        throw new InvalidOperationException("Writer is not at the correct position for instruction.");
#endif

      instruction.Write(writer);
    }

    return writer.GetBuffer();
  }

  /// <summary>
  /// 根据伪指令收集函数、源码位置、语句区间和作用域信息；按调试级别逐级丢弃更详细的信息，
  /// 并对相邻重复项去重，避免调试器在同一地址看到多条记录。
  /// </summary>
  private MondDebugInfo GenerateDebugInfo(string sourceFileName, string sourceCode) {
    if (Options.DebugInfo == MondDebugInfoLevel.None)
      return new MondDebugInfo(sourceFileName, null, null, null, null, null);

    if (Options.DebugInfo <= MondDebugInfoLevel.StackTrace)
      sourceCode = null;

    var prevName = -1;

    var functions = AllInstructions()
      .Where(i => i.Type == InstructionType.Function)
      .Select(i => {
        var name = ((ConstantOperand<string>)i.Operands[0]).Id;
        return new MondDebugInfo.Function(i.Offset, name);
      })
      // 同名函数可能对应多条 Function 伪指令，只保留首次出现的地址
      .Where(f => {
        if (f.Name == prevName)
          return false;

        prevName = f.Name;

        return true;
      })
      .ToList();

    var prevLineNumber = -1;
    var prevColumnNumber = -1;

    var lines = AllInstructions()
      .Where(i => i.Type == InstructionType.Position)
      .Select(i => {
        var line = ((ImmediateOperand)i.Operands[0]).Value;
        var column = ((ImmediateOperand)i.Operands[1]).Value;

        return new MondDebugInfo.Position(i.Offset, line, column);
      })
      // 连续位置标记去重，减少调试器保存的映射数量
      .Where(l => {
        if (l.LineNumber == prevLineNumber && l.ColumnNumber == prevColumnNumber)
          return false;

        prevLineNumber = l.LineNumber;
        prevColumnNumber = l.ColumnNumber;

        return true;
      })
      .ToList();

    if (Options.DebugInfo <= MondDebugInfoLevel.StackTrace)
      return new MondDebugInfo(sourceFileName, sourceCode, functions, lines, null, null);

    var prevAddress = -1;

    var statements = AllInstructions()
      .Where(i => i.Type == InstructionType.Statement)
      .Select(s => {
        var startLine = ((ImmediateOperand)s.Operands[0]).Value;
        var startColumn = ((ImmediateOperand)s.Operands[1]).Value;
        var endLine = ((ImmediateOperand)s.Operands[2]).Value;
        var endColumn = ((ImmediateOperand)s.Operands[3]).Value;

        return new MondDebugInfo.Statement(s.Offset, startLine, startColumn, endLine, endColumn);
      })
      .Where(s => {
        if (s.Address == prevAddress)
          return false;

        prevAddress = s.Address;
        return true;
      })
      .ToList();

    var scopes = AllInstructions()
      .Where(i => i.Type == InstructionType.Scope)
      .Select(s => {
        var id = ((ImmediateOperand)s.Operands[0]).Value;
        var frameIndex = ((ImmediateOperand)s.Operands[1]).Value;
        var depth = ((ImmediateOperand)s.Operands[2]).Value;
        var parentId = ((ImmediateOperand)s.Operands[3]).Value;
        var start = ((LabelOperand)s.Operands[4]).Position;
        var end = ((LabelOperand)s.Operands[5]).Position - 1;
        var identOperands = ((DeferredOperand<ListOperand<DebugIdentifierOperand>>)s.Operands[6]).Value.Operands;

        if (!start.HasValue || !end.HasValue)
          throw new Exception("scope labels not bound");

        var identifiers = identOperands
          .Select(i => new MondDebugInfo.Identifier(i.Name.Id, i.IsReadOnly, i.IsGlobal, i.IsCaptured, i.IsArgument, i.Id))
          .ToList();

        return new MondDebugInfo.Scope(id, frameIndex, depth, parentId, start.Value, end.Value, identifiers);
      })
      .OrderBy(s => s.Id)
      .ToList();

    return new MondDebugInfo(sourceFileName, sourceCode, functions, lines, statements, scopes);
  }

  /// <summary>
  /// 汇总所有函数上下文的指令列表并缓存；编译结束前上下文数量不再变化，因此结果可安全复用。
  /// </summary>
  private IEnumerable<Instruction> AllInstructions() {
    return _instructions ??= _contexts.SelectMany(c => c.Instructions).ToList();
  }

  /// <summary>
  /// 登记新函数上下文，使其指令参与后续的标签补丁与字节码生成。
  /// </summary>
  public void RegisterFunction(FunctionContext context) {
    _contexts.Add(context);
  }

  /// <summary>
  /// 分配全局唯一的标签；name 仅用于诊断，不影响跳转语义。
  /// </summary>
  public LabelOperand MakeLabel(string name = null) {
    return new LabelOperand(_labelIndex++, name);
  }
}
