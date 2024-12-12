using System.Collections;
using FInterpreter.CodeAnalysis.Symbols;
using FInterpreter.CodeAnalysis.Syntax;
using FInterpreter.CodeAnalysis.Text;

namespace FInterpreter.CodeAnalysis.Diagnostics;

internal sealed class DiagnosticBag : IEnumerable<Diagnostic>
{
    private readonly List<Diagnostic> _diagnostics = [];

    public IEnumerator<Diagnostic> GetEnumerator()
    {
        return _diagnostics.GetEnumerator();
    }

    IEnumerator IEnumerable.GetEnumerator()
    {
        return GetEnumerator();
    }

    public void AddRange(DiagnosticBag diagnostics)
    {
        _diagnostics.AddRange(diagnostics._diagnostics);
    }

    public void AddRange(IEnumerable<Diagnostic> diagnostics)
    {
        _diagnostics.AddRange(diagnostics);
    }

    private void Report(TextLocation location, string message)
    {
        var diagnostic = new Diagnostic(location, message);
        _diagnostics.Add(diagnostic);
    }

    #region Lexer
    public void ReportBadCharacter(TextLocation location, char character)
    {
        var message = $"Bad character in input: '{character}'.";
        Report(location, message);
    }

    public void ReportInvalidValue(TextLocation location, string numberText, TypeSymbol typeSymbol)
    {
        var message = $"The value '{numberText}' is not a valid <{typeSymbol}>.";
        Report(location, message);
    }

    public void ReportUnterminatedString(TextLocation location)
    {
        var message = $"Unterminated string literal.";
        Report(location, message);
    }
    #endregion Lexer

    #region Parser
    public void ReportUnexpectedToken(TextLocation location, SyntaxKind currentKind, SyntaxKind expectedKind)
    {
        var message = $"Unexpected token <{currentKind}>. Expected <{expectedKind}>.";
        Report(location, message);
    }
    #endregion Parser

    #region Type
    public void ReportVoidVariableType(TextLocation location, string keywordText)
    {
        var message = $"A {keywordText} cannot be declared with the type <void>.";
        Report(location, message);
    }

    public void ReportVoidExpressionType(TextLocation location)
    {
        var message = $"The expression is not expected to have a return type of <void>.";
        Report(location, message);
    }

    public void ReportUndefinedType(TextLocation location, string typeName)
    {
        var message = $"'{typeName}' is not a valid type name.";
        Report(location, message);
    }
    #endregion Type

    #region Conversion
    public void ReportCannotConvert(TextLocation location, TypeSymbol fromType, TypeSymbol toType)
    {
        var message = $"Cannot convert expression type from <{fromType}> to <{toType}>.";
        Report(location, message);
    }

    public void ReportCannotConvertImplicitly(TextLocation location, TypeSymbol fromType, TypeSymbol toType)
    {
        var message = $"Cannot convert expression type from <{fromType}> to <{toType}>. An explicit conversion exists. Are you missing a cast?";
        Report(location, message);
    }
    #endregion Conversion

    #region Symbol    
    public void ReportInvalidSymbolName(TextLocation location, string symbolName)
    {
        var message = $"'{symbolName}' is a reserved keyword and cannot be used as an identifier.";
        Report(location, message);
    }

    public void ReportSymbolAlreadyDeclared(TextLocation location, string symbolName)
    {
        var message = $"'{symbolName}' is already declared in the current scope.";
        Report(location, message);
    }
    #endregion Symbol

    #region Variable Declaration
    public void ReportMissingVariableName(TextLocation location)
    {
        var message = $"Variable name cannot be empty.";
        Report(location, message);
    }
    #endregion Variable Declaration  

    #region Name Expression
    public void ReportNotAVariable(TextLocation location)
    {
        var message = $"The expression does not represent a valid variable.";
        Report(location, message);
    }
    #endregion Name Expression

    #region Assignment Expression
    public void ReportNotAValidAssignee(TextLocation location)
    {
        var message = $"The expression does not represent a valid assignee.";
        Report(location, message);
    }
    
    public void ReportCannotAssign(TextLocation location, string variableName)
    {
        var message = $"Variable '{variableName}' is read only and cannot be assigned to.";
        Report(location, message);
    }
    #endregion Assignment Expression

    #region Computation Operation
    public void ReportUndefinedUnaryOperator(TextLocation location, string @operator, TypeSymbol type)
    {
        var message = $"Unary operator '{@operator}' is not defined for type <{type}>.";
        Report(location, message);
    }

    public void ReportUndefinedBinaryOperator(TextLocation location, string @operator, TypeSymbol leftType,
                                              TypeSymbol rightType)
    {
        var message = $"Binary operator '{@operator}' is not defined for types <{leftType}> and <{rightType}>.";
        Report(location, message);
    }
    #endregion Computation Operation

    #region Blocks & Loops
    public void ReportInvalidStatementStart(TextLocation location, string keywordText)
    {
        var message = $"The '{keywordText}' statement body must be enclosed in a block.";
        Report(location, message);
    }

    public void ReportInvalidLoopKeyword(TextLocation location, string keywordText)
    {
        var message = $"The '{keywordText}' keyword must be used within a loop body.";
        Report(location, message);
    }
    #endregion Blocks & Loops

    #region Arrays
    internal void ReportIndexNotANumber(TextLocation location)
    {
        var message = $"Index expression must return be an integer.";
        Report(location, message);
    }

    internal void ReportCannotApplyIndexing(TextLocation location, TypeSymbol type)
    {
        var message = $"Cannot apply indexing on type <{type}>.";
        Report(location, message);
    }
    #endregion Arrays

    #region Parameters
    internal void ReportMissingParameterName(TextLocation location)
    {
        var message = $"Parameter name cannot be empty.";
        Report(location, message);
    }

    public void ReportParameterAlreadyDeclared(TextLocation location, string parameterName)
    {
        var message = $"A parameter with the name '{parameterName}' has already been declared.";
        Report(location, message);
    }
    #endregion Parameters

    #region Function Declaration
    public void ReportMissingFunctionName(TextLocation location)
    {
        var message = $"Function name cannot be empty.";
        Report(location, message);
    }

    public void ReportInvalidFunctionBody(TextLocation location)
    {
        var message = $"Function body must be enclosed in a block.";
        Report(location, message);
    }
    #endregion Function Declaration

    #region Function Return
    public void ReportInvalidReturn(TextLocation location)
    {
        var message = $"'return' must be called within a function.";
        Report(location, message);
    }

    public void ReportInvalidReturnExpression(TextLocation location, string functionName)
    {
        var message = $"Function '{functionName}' does not return a value. The return keyword must not be followed by an expression.";
        Report(location, message);
    }

    public void ReportMissingReturnExpression(TextLocation location, string functionName)
    {
        var message = $"Function '{functionName}' is expected to return a value.";
        Report(location, message);
    }

    public void ReportInvalidReturnType(TextLocation location, string functionName, TypeSymbol expectedType, TypeSymbol actualType)
    {
        var message = $"Function '{functionName}' is expected to return a value of type <{expectedType}> but is returning a value of type <{actualType}>.";
        Report(location, message);
    }

    public void ReportAllPathsMustReturn(TextLocation location)
    {
        var message = $"Not all code paths return a valid value.";
        Report(location, message);
    }
    #endregion Function Return

    #region Function Call
    public void ReportNotAFunction(TextLocation location)
    {
        var message = $"The expression does not represent a valid function.";
        Report(location, message);
    }
    
    public void ReportIncorrectArgumentCount(TextLocation location, string kind, string name, int expectedCount, int actualCount)
    {
        var message = $"{kind} '{name}' requires [{expectedCount}] argument(s) but was given [{actualCount}] argument(s).";
        Report(location, message);
    }

    public void ReportIncorrectArgumentType(TextLocation location, string parameterName, TypeSymbol expectedType, TypeSymbol actualType)
    {
        var message = $"Parameter '{parameterName}' expects an argument of type <{expectedType}> but was given an argument of type <{actualType}>.";
        Report(location, message);
    }
    #endregion Function Call

    #region Class Declaration
    public void ReportMissingClassName(TextLocation location)
    {
        var message = $"Class name cannot be empty.";
        Report(location, message);
    }

    public void ReportInvalidClassBody(TextLocation location)
    {
        var message = $"Class body must be enclosed in a block.";
        Report(location, message);
    }
    #endregion Class Declaration

    #region Class Initialization
    public void ReportNotAClass(TextLocation location)
    {
        var message = $"The expression does not represent a valid class.";
        Report(location, message);
    }
    #endregion Class Initialization

    #region Class Member
    public void ReportNotAClassMember(TextLocation location, string memberName, string memberType, string className)
    {
        var message = $"'{memberName}' is not a {memberType} defined in the class '{className}'.";
        Report(location, message);
    }
    #endregion Class Member

    #region Import
    internal void ReportMissingPath(TextLocation location)
    {
        Report(location, "Import file path name cannot be empty.");
    }

    internal void ReportInvalidImportFile(TextLocation location, string path)
    {
        Report(location, $"Could not find the import file: '{path}'.");
    }

    internal void ReportInvalidImportVariable(TextLocation location, string linkedSymbolName, string path)
    {
        Report(location, $"Could not find the symbol '{linkedSymbolName}' in the file located at '{path}'.");
    }

    internal void ReportFileLoop(TextLocation location, List<string> loop)
    {
        Report(location, $"The imports in the following files are creating a loop: \n{string.Join('\n', loop)}");
    }
    #endregion Import
}