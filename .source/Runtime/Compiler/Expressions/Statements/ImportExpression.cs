using System;
using System.Collections.Generic;

namespace Fishwork.Mond.Compiler.Expressions.Statements;

/// <summary>
/// 表示 import 语句（import mod; 或 import { a, b } from "mod";）。
/// 编译时调用 require(moduleName)，将结果绑定为单个只读名字，或按对象解构为多个只读字段，
/// 用于脚本模块之间共享接口与数据。
/// </summary>
internal class ImportExpression : Expression, IStatementExpression {
  public string ModuleName { get; }
  public string BindName { get; }
  public List<DestructuredObjectExpression.Field> Fields { get; }

  public bool HasChildren => false;

  private DestructuredObjectExpression _destructureExpression;

  /// <summary>
  /// 创建把整个模块导出对象绑定到单一名字的 import 语句。
  /// </summary>
  /// <param name="bindName">接收模块导出对象的名字，绑定为只读。</param>
  public ImportExpression(Token token, string moduleName, string bindName)
    : base(token) {
    if (string.IsNullOrWhiteSpace(moduleName))
      throw new ArgumentException(nameof(moduleName));
    if (string.IsNullOrWhiteSpace(bindName))
      throw new ArgumentException(nameof(bindName));

    ModuleName = moduleName;
    BindName = bindName;
    Fields = [];
  }

  /// <summary>
  /// 创建按字段解构模块导出对象的 import 语句，内部复用对象解构节点完成绑定。
  /// </summary>
  /// <param name="fields">要导入的导出字段名及本地别名。</param>
  public ImportExpression(Token token, string moduleName, List<DestructuredObjectExpression.Field> fields)
    : base(token) {
    if (string.IsNullOrWhiteSpace(moduleName))
      throw new ArgumentException(nameof(moduleName));

    ModuleName = moduleName;
    BindName = null;
    Fields = fields ?? [];

    _destructureExpression = new DestructuredObjectExpression(Token, Fields, null, true);
  }

  /// <summary>
  /// 生成 import 字节码：调用 require(moduleName)，把返回值存为绑定名或交给对象解构节点处理。
  /// </summary>
  public override int Compile(FunctionContext context) {
    // require 必须存在，否则无法加载模块
    var require = context.Identifier("require");
    if (require == null && !context.Compiler.Options.UseImplicitGlobals) throw new MondCompilerException(this, CompilerError.ImportMissingRequire);

    context.Position(Token);

    var stack = 0;
    if (require == null) {
      stack += context.LoadGlobal();
      stack += context.Load(context.String("require"));
    } else {
      stack += context.Load(require);
    }

    stack += context.Load(context.String(ModuleName));
    stack += context.Call(1, []);

    CheckStack(stack, 1);

    // 整模块绑定直接保存 require 结果；解构形式复用对象解构节点按字段绑定
    if (BindName != null) {
      if (context.Compiler.Options.MakeRootDeclarationsGlobal) {
        stack += context.LoadGlobal();
        stack += context.StoreField(context.String(BindName));
      } else {
        stack += context.Store(context.Identifier(BindName));
      }
    } else {
      stack += _destructureExpression.Compile(context);
    }

    CheckStack(stack, 0);
    return stack;
  }

  /// <summary>
  /// 注册整模块绑定的只读名字，或简化内部的对象解构节点；重名时抛出编译错误。
  /// </summary>
  public override Expression Simplify(SimplifyContext context) {
    if (BindName != null) {
      if (!context.MakeDeclarationsGlobal && !context.DefineIdentifier(BindName, true)) throw new MondCompilerException(this, CompilerError.IdentifierAlreadyDefined, BindName);
    } else {
      _destructureExpression.Simplify(context);
    }

    return this;
  }

  public override void SetParent(Expression parent) {
    base.SetParent(parent);
  }

  public override T Accept<T>(IExpressionVisitor<T> visitor) {
    return visitor.Visit(this);
  }
}
