using System.Collections;
using FInterpreter.CodeAnalysis.Text;

namespace FInterpreter.CodeAnalysis.Diagnostics;

/// <summary>
/// Collects diagnostics produced during lexing, parsing and later analysis phases.
/// Acts as a simple list wrapper and exposes helpers to report common diagnostic kinds.
/// </summary>
internal sealed class DiagnosticBag : IEnumerable<Diagnostic>
{
    private readonly List<Diagnostic> _diagnostics = [];

    /// <summary>
    /// Number of diagnostics in the bag.
    /// </summary>
    public int Count => _diagnostics.Count;

    /// <summary>
    /// Adds a diagnostic to the bag.
    /// </summary>
    public void Add(Diagnostic diagnostic)
    {
        ArgumentNullException.ThrowIfNull(diagnostic);
        _diagnostics.Add(diagnostic);
    }

    /// <summary>
    /// Adds all diagnostics from <paramref name="diagnostics"/> to this bag.
    /// </summary>
    /// <param name="diagnostics">The diagnostic bag whose diagnostics will be appended.</param>
    public void AddRange(DiagnosticBag diagnostics)
    {
        ArgumentNullException.ThrowIfNull(diagnostics);
        _diagnostics.AddRange(diagnostics._diagnostics);
    }

    /// <summary>
    /// Adds a collection of diagnostics to the bag.
    /// </summary>
    public void AddRange(IEnumerable<Diagnostic> diagnostics)
    {
        ArgumentNullException.ThrowIfNull(diagnostics);
        _diagnostics.AddRange(diagnostics);
    }

    /// <summary>
    /// Returns an enumerator that iterates through the diagnostics in this bag.
    /// </summary>
    public IEnumerator<Diagnostic> GetEnumerator() => _diagnostics.GetEnumerator();

    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

    /// <summary>
    /// Creates and records a diagnostic at the specified <paramref name="location"/> with the given <paramref name="message"/>.
    /// </summary>
    /// <param name="location">The source location associated with the diagnostic.</param>
    /// <param name="message">The diagnostic message text.</param>
    private void Report(TextLocation location, string message)
    {
        var diagnostic = new Diagnostic(location, message);
        _diagnostics.Add(diagnostic);
    }

    #region Lexer
    /// <summary>
    /// Reports an unexpected character encountered by the lexer.
    /// </summary>
    /// <param name="location">The location of the bad character.</param>
    /// <param name="character">The invalid character.</param>
    public void ReportBadCharacter(TextLocation location, char character)
    {
        var message = $"Bad character in input: '{character}'.";
        Report(location, message);
    }

    /// <summary>
    /// Reports an invalid literal value for a given target type.
    /// </summary>
    /// <param name="location">The location of the invalid value.</param>
    /// <param name="value">The textual value that could not be parsed.</param>
    /// <param name="type">The expected target type name.</param>
    public void ReportInvalidValue(TextLocation location, string value, string type)
    {
        var message = $"The value '{value}' is not a valid <{type}>.";
        Report(location, message);
    }

    /// <summary>
    /// Reports an unterminated string literal token.
    /// </summary>
    /// <param name="location">The approximate location where the string was opened.</param>
    public void ReportUnterminatedString(TextLocation location)
    {
        Report(location, "Unterminated string literal.");
    }
    #endregion Lexer

    #region Parser
    /// <summary>
    /// Reports an unexpected token encountered by the parser.
    /// </summary>
    /// <param name="location">The location of the unexpected token.</param>
    /// <param name="current">The actual token text found.</param>
    /// <param name="expected">The token text that was expected.</param>
    public void ReportUnexpectedToken(TextLocation location, string current, string expected)
    {
        var message = $"Unexpected token <{current}>. Expected <{expected}>.";
        Report(location, message);
    }
    #endregion Parser

    #region Type
    /// <summary>
    /// Reports an attempt to declare a variable using the void type.
    /// </summary>
    /// <param name="location">The location of the variable declaration.</param>
    /// <param name="keyword">The declaration keyword (for example 'var' or similar).</param>
    public void ReportVoidVariableType(TextLocation location, string keyword)
    {
        var message = $"A {keyword} cannot be declared with the type <void>.";
        Report(location, message);
    }

    /// <summary>
    /// Reports an expression that unexpectedly has the void type.
    /// </summary>
    /// <param name="location">The location of the expression.</param>
    public void ReportVoidExpressionType(TextLocation location)
    {
        var message = $"The expression is not expected to have a return type of <void>.";
        Report(location, message);
    }

    /// <summary>
    /// Reports an undefined type name.
    /// </summary>
    /// <param name="location">The location of the type reference.</param>
    /// <param name="type">The referenced type name.</param>
    public void ReportUndefinedType(TextLocation location, string type)
    {
        var message = $"'{type}' is not a valid type name.";
        Report(location, message);
    }
    #endregion Type

    #region Conversion
    /// <summary>
    /// Reports a failed type conversion between two types.
    /// </summary>
    /// <param name="location">The location of the conversion.</param>
    /// <param name="fromType">The source type name.</param>
    /// <param name="toType">The destination type name.</param>
    public void ReportCannotConvert(TextLocation location, string fromType, string toType)
    {
        var message = $"Cannot convert expression type from <{fromType}> to <{toType}>.";
        Report(location, message);
    }

    /// <summary>
    /// Reports that an implicit conversion is not available and an explicit cast is required.
    /// </summary>
    /// <param name="location">The location of the conversion attempt.</param>
    /// <param name="fromType">The source type name.</param>
    /// <param name="toType">The destination type name.</param>
    public void ReportCannotConvertImplicitly(TextLocation location, string fromType, string toType)
    {
        var message = $"Cannot convert expression type from <{fromType}> to <{toType}>. An explicit conversion exists. Are you missing a cast?";
        Report(location, message);
    }
    #endregion Conversion

    #region Symbol    
    /// <summary>
    /// Reports the use of a reserved keyword as an identifier.
    /// </summary>
    /// <param name="location">The location of the identifier.</param>
    /// <param name="symbol">The identifier text.</param>
    public void ReportInvalidSymbolName(TextLocation location, string symbol)
    {
        var message = $"'{symbol}' is a reserved keyword and cannot be used as an identifier.";
        Report(location, message);
    }

    /// <summary>
    /// Reports that a symbol was already declared in the same scope.
    /// </summary>
    /// <param name="location">The location of the new declaration.</param>
    /// <param name="symbol">The symbol name that conflicts.</param>
    public void ReportSymbolAlreadyDeclared(TextLocation location, string symbol)
    {
        var message = $"'{symbol}' is already declared in the current scope.";
        Report(location, message);
    }
    #endregion Symbol

    #region Variable Declaration
    /// <summary>
    /// Reports a missing variable name in a declaration.
    /// </summary>
    /// <param name="location">The location of the declaration.</param>
    public void ReportMissingVariableName(TextLocation location)
    {
        var message = $"Variable name cannot be empty.";
        Report(location, message);
    }
    #endregion Variable Declaration  

    #region Expression
    /// <summary>
    /// Reports an expression that is invalid to use as a statement.
    /// </summary>
    /// <param name="location">The location of the expression.</param>
    public void ReportInvalidExpression(TextLocation location)
    {
        var message = $"Only assignment, call and and new object expressions can be used as a statement.";
        Report(location, message);
    }
    #endregion Expression

    #region Name Expression
    /// <summary>
    /// Reports that an expression does not represent a variable name.
    /// </summary>
    /// <param name="location">The location of the expression.</param>
    public void ReportNotAVariable(TextLocation location)
    {
        var message = $"The expression does not represent a valid variable.";
        Report(location, message);
    }
    #endregion Name Expression

    #region Assignment Expression
    /// <summary>
    /// Reports that an expression cannot be used as an assignee.
    /// </summary>
    /// <param name="location">The location of the expression.</param>
    public void ReportNotAValidAssignee(TextLocation location)
    {
        var message = $"The expression does not represent a valid assignee.";
        Report(location, message);
    }

    /// <summary>
    /// Reports an attempt to assign to a read-only variable.
    /// </summary>
    /// <param name="location">The location of the assignment.</param>
    /// <param name="variable">The read-only variable name.</param>
    public void ReportCannotAssign(TextLocation location, string variable)
    {
        var message = $"Variable '{variable}' is read only and cannot be assigned to.";
        Report(location, message);
    }
    #endregion Assignment Expression

    #region Computation Operation
    /// <summary>
    /// Reports an undefined unary operator for the given operand type.
    /// </summary>
    /// <param name="location">The location of the operator.</param>
    /// <param name="operator">The operator text.</param>
    /// <param name="type">The operand type name.</param>
    public void ReportUndefinedUnaryOperator(TextLocation location, string @operator, string type)
    {
        var message = $"Unary operator '{@operator}' is not defined for type <{type}>.";
        Report(location, message);
    }

    /// <summary>
    /// Reports an undefined binary operator for the given operand types.
    /// </summary>
    /// <param name="location">The location of the operator.</param>
    /// <param name="operator">The operator text.</param>
    /// <param name="leftType">The left operand type name.</param>
    /// <param name="rightType">The right operand type name.</param>
    public void ReportUndefinedBinaryOperator(
      TextLocation location, string @operator, string leftType, string rightType)
    {
        var message = $"Binary operator '{@operator}' is not defined for types <{leftType}> and <{rightType}>.";
        Report(location, message);
    }
    #endregion Computation Operation

    #region Blocks & Loops
    /// <summary>
    /// Reports that a statement body must be enclosed in a block.
    /// </summary>
    /// <param name="location">The start location of the statement.</param>
    /// <param name="keyword">The statement keyword.</param>
    public void ReportInvalidStatementStart(TextLocation location, string keyword)
    {
        var message = $"The '{keyword}' statement body must be enclosed in a block.";
        Report(location, message);
    }

    /// <summary>
    /// Reports misuse of a loop-only keyword outside a loop.
    /// </summary>
    /// <param name="location">The location of the keyword.</param>
    /// <param name="keyword">The loop keyword.</param>
    public void ReportInvalidLoopKeyword(TextLocation location, string keyword)
    {
        var message = $"The '{keyword}' keyword must be used within a loop body.";
        Report(location, message);
    }
    #endregion Blocks & Loops

    #region Arrays
    /// <summary>
    /// Reports that an index expression does not evaluate to an integer.
    /// </summary>
    /// <param name="location">The location of the index expression.</param>
    public void ReportIndexNotANumber(TextLocation location)
    {
        var message = $"Index expression must return be an integer.";
        Report(location, message);
    }

    /// <summary>
    /// Reports an attempt to index into a non-indexable type.
    /// </summary>
    /// <param name="location">The location of the indexing operation.</param>
    /// <param name="type">The type being indexed.</param>
    public void ReportCannotApplyIndexing(TextLocation location, string type)
    {
        var message = $"Cannot apply indexing on type <{type}>.";
        Report(location, message);
    }
    #endregion Arrays

    #region Import
    /// <summary>
    /// Reports a missing module name in an import statement.
    /// </summary>
    /// <param name="location">The location of the import declaration.</param>
    internal void ReportMissingModuleName(TextLocation location)
    {
        var message = $"Module name cannot be empty.";
        Report(location, message);
    }

    /// <summary>
    /// Reports a missing path in an import statement.
    /// </summary>
    /// <param name="location">The location of the import declaration.</param>
    public void ReportMissingPath(TextLocation location)
    {
        Report(location, "Import file path cannot be empty.");
    }

    /// <summary>
    /// Reports that the import file could not be found.
    /// </summary>
    /// <param name="location">The location of the import declaration.</param>
    /// <param name="path">The requested import file path.</param>
    public void ReportInvalidImportFile(TextLocation location, string path)
    {
        Report(location, $"Could not find the import file: '{path}'.");
    }

    /// <summary>
    /// Reports that a symbol referenced by an import could not be found in the target file.
    /// </summary>
    /// <param name="location">The location of the import declaration.</param>
    /// <param name="symbol">The symbol name being imported.</param>
    /// <param name="path">The path of the imported file.</param>
    public void ReportInvalidImport(TextLocation location, string symbol, string path)
    {
        Report(location, $"Could not find the symbol '{symbol}' in the file located at '{path}'.");
    }

    /// <summary>
    /// Reports that imports form a cycle across the provided file list.
    /// </summary>
    /// <param name="location">The location where the cycle was detected.</param>
    /// <param name="loop">The ordered list of file paths participating in the import cycle.</param>
    public void ReportFileLoop(TextLocation location, IEnumerable<string> loop)
    {
        Report(location, $"The imports in the following files are creating a loop: \n{string.Join('\n', loop)}");
    }
    #endregion Import

    #region Property Declaration
    /// <summary>
    /// Reports a missing property name in a property declaration.
    /// </summary>
    /// <param name="location">The location of the declaration.</param>
    public void ReportMissingPropertyName(TextLocation location)
    {
        var message = "Property name cannot be empty.";
        Report(location, message);
    }
    #endregion Property Declaration

    #region Parameters
    /// <summary>
    /// Reports a missing parameter name.
    /// </summary>
    /// <param name="location">The location of the parameter declaration.</param>
    public void ReportMissingParameterName(TextLocation location)
    {
        var message = $"Parameter name cannot be empty.";
        Report(location, message);
    }

    /// <summary>
    /// Reports a duplicated parameter name in a parameter list.
    /// </summary>
    /// <param name="location">The location of the parameter declaration.</param>
    /// <param name="parameter">The duplicated parameter name.</param>
    public void ReportParameterAlreadyDeclared(TextLocation location, string parameter)
    {
        var message = $"A parameter with the name '{parameter}' has already been declared.";
        Report(location, message);
    }
    #endregion Parameters

    #region Function Declaration
    /// <summary>
    /// Reports a missing function name in a function declaration.
    /// </summary>
    /// <param name="location">The location of the function declaration.</param>
    public void ReportMissingFunctionName(TextLocation location)
    {
        var message = $"Function name cannot be empty.";
        Report(location, message);
    }

    /// <summary>
    /// Reports that a function body must be a block.
    /// </summary>
    /// <param name="location">The location of the function declaration.</param>
    public void ReportInvalidFunctionBody(TextLocation location)
    {
        var message = $"Function body must be enclosed in a block.";
        Report(location, message);
    }
    #endregion Function Declaration

    #region Function Return
    /// <summary>
    /// Reports a 'return' used outside of a function.
    /// </summary>
    /// <param name="location">The location of the return keyword.</param>
    public void ReportInvalidReturn(TextLocation location)
    {
        var message = $"'return' must be called within a function.";
        Report(location, message);
    }

    /// <summary>
    /// Reports providing a return expression for a void function.
    /// </summary>
    /// <param name="location">The location of the return.</param>
    /// <param name="function">The function name.</param>
    public void ReportInvalidReturnExpression(TextLocation location, string function)
    {
        var message = $"Function '{function}' does not return a value. The return keyword must not be followed by an expression.";
        Report(location, message);
    }

    /// <summary>
    /// Reports a missing return expression when the function is expected to return a value.
    /// </summary>
    /// <param name="location">The location of the return.</param>
    /// <param name="function">The function name.</param>
    public void ReportMissingReturnExpression(TextLocation location, string function)
    {
        var message = $"Function '{function}' is expected to return a value.";
        Report(location, message);
    }

    /// <summary>
    /// Reports that not all code paths return a value from a function that must return.
    /// </summary>
    /// <param name="location">The location relevant to the function.</param>
    public void ReportAllPathsMustReturn(TextLocation location)
    {
        var message = $"Not all code paths return a valid value.";
        Report(location, message);
    }
    #endregion Function Return

    #region Function Call
    /// <summary>
    /// Reports that an expression does not resolve to a function.
    /// </summary>
    /// <param name="location">The location of the call expression.</param>
    public void ReportNotAFunction(TextLocation location)
    {
        var message = $"The expression does not represent a valid function.";
        Report(location, message);
    }

    /// <summary>
    /// Reports an incorrect argument count for a function or method call.
    /// </summary>
    /// <param name="location">The location of the call.</param>
    /// <param name="kind">The kind of callable (e.g. 'function' or 'method').</param>
    /// <param name="name">The callable name.</param>
    /// <param name="expected">The expected number of arguments.</param>
    /// <param name="actual">The actual number of arguments provided.</param>
    public void ReportIncorrectArgumentCount(TextLocation location, string kind, string name, int expected, int actual)
    {
        var message = $"{kind} '{name}' requires [{expected}] argument(s) but was given [{actual}] argument(s).";
        Report(location, message);
    }

    /// <summary>
    /// Reports an argument whose type does not match the parameter's expected type.
    /// </summary>
    /// <param name="location">The location of the argument expression.</param>
    /// <param name="parameter">The parameter name.</param>
    /// <param name="expected">The expected type name.</param>
    /// <param name="actual">The actual argument type name.</param>
    public void ReportIncorrectArgumentType(TextLocation location, string parameter, string expected, string actual)
    {
        var message = $"Parameter '{parameter}' expects an argument of type <{expected}> but was given an argument of type <{actual}>.";
        Report(location, message);
    }
    #endregion Function Call

    #region Class Declaration
    /// <summary>
    /// Reports a missing class name in a class declaration.
    /// </summary>
    /// <param name="location">The location of the class declaration.</param>
    public void ReportMissingClassName(TextLocation location)
    {
        var message = $"Class name cannot be empty.";
        Report(location, message);
    }

    /// <summary>
    /// Reports that a class body must be enclosed by a block.
    /// </summary>
    /// <param name="location">The location of the class declaration.</param>
    public void ReportInvalidClassBody(TextLocation location)
    {
        var message = $"Class body must be enclosed in a block.";
        Report(location, message);
    }
    #endregion Class Declaration

    #region Class Initialization
    /// <summary>
    /// Reports that an expression does not represent a class for initialization.
    /// </summary>
    /// <param name="location">The location of the expression.</param>
    public void ReportNotAClass(TextLocation location)
    {
        var message = $"The expression does not represent a valid class.";
        Report(location, message);
    }
    #endregion Class Initialization

    #region Class Member
    /// <summary>
    /// Reports a missing or invalid class member for the given class.
    /// </summary>
    /// <param name="location">The location of the member access.</param>
    /// <param name="member">The member name requested.</param>
    /// <param name="type">The expected member type (e.g. 'method' or 'property').</param>
    /// <param name="class">The class name.</param>
    public void ReportNotAClassMember(TextLocation location, string member, string type, string @class)
    {
        var message = $"'{member}' is not a {type} defined in the class '{@class}'.";
        Report(location, message);
    }

    /// <summary>
    /// Reports an invalid member expression (malformed member access).
    /// </summary>
    /// <param name="location">The location of the member expression.</param>
    public void ReportInvalidMemberExpression(TextLocation location)
    {
        var message = $"Invalid member expression.";
        Report(location, message);
    }

    /// <summary>
    /// Reports that a member is not exported and therefore cannot be accessed externally.
    /// </summary>
    /// <param name="location">The location of the access.</param>
    /// <param name="name">The member name.</param>
    /// <param name="type">The member kind (for example 'method' or 'property').</param>
    public void ReportNotAnExportedMember(TextLocation location, string name, string type)
    {
        Report(location, $"The {type} '{name}' is not defined as an exported member.");
    }
    #endregion Class Member
}