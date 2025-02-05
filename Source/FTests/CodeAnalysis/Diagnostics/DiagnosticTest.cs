using FInterpreter.CodeAnalysis;
using FInterpreter.CodeAnalysis.Syntax;
using Xunit;

namespace FTests.CodeAnalysis;

public class DiagnosticTest
{
    private static readonly string filePath = @"..\..\..\CodeAnalysis\Diagnostics\Code\Tester.fl";

    #region Lexer
    [Fact]
    internal void Lexer_Lex_BadCharacter()
    {
        var text = @"
            ‹$›2;
        ";

        var diagnostics = @$"
            Bad character in input: '$'.
        ";

        AssertDiagnostics(text, diagnostics);
    }

    [Fact]
    internal void Lexer_ReadString_UnterminatedString()
    {
        var text = "‹\"›Arsenal\n;";

        var diagnostics = @$"
            Unterminated string literal.
        ";

        AssertDiagnostics(text, diagnostics);
    }

    [Fact]
    internal void Lexer_ReadNumber_InvalidNumber()
    {
        var text = "let a: double = ‹10.›‹;›";

        var diagnostics = @$"
            The value '10.' is not a valid <double>.
            Unexpected token <EndOfLineToken>. Expected <IdentifierToken>.
        ";

        AssertDiagnostics(text, diagnostics);
    }
    #endregion Lexer

    #region Parser
    [Fact]
    internal void Parser_ParenthesisExpression_InfiniteLoop()
    {
        var text = @"
            {
                ‹‹)››
            }
        ";

        var diagnostics = @$"
            Unexpected token <CloseParenthesisToken>. Expected <IdentifierToken>.
            Unexpected token <CloseParenthesisToken>. Expected <EndOfLineToken>.
        ";

        AssertDiagnostics(text, diagnostics);
    }

    [Fact]
    internal void Parser_FunctionDeclaration_UnexpectedToken()
    {
        var text = @"
            ‹function›‹(›) {}
        ";

        var diagnostics = @$"
            Function name cannot be empty.
            Unexpected token <OpenParenthesisToken>. Expected <IdentifierToken>.
        ";

        AssertDiagnostics(text, diagnostics);
    }
    #endregion Parser

    #region Variable Declaration
    [Fact]
    internal void Binder_VariableDeclaration_MissingName()
    {
        var text = @"
            ‹let› ‹:› int = 10;
        ";

        var diagnostics = $@"
            Variable name cannot be empty.
            Unexpected token <ColonToken>. Expected <IdentifierToken>.
        ";

        AssertDiagnostics(text, diagnostics);
    }

    [Fact]
    internal void Binder_VariableDeclaration_InvalidName1()
    {
        var text = @"
            let ‹int›: int = 10;
        ";

        var diagnostics = $@"
            'int' is a reserved keyword and cannot be used as an identifier.
        ";

        AssertDiagnostics(text, diagnostics);
    }

    [Fact]
    internal void Binder_VariableDeclaration_InvalidName2()
    {
        var text = @"
            let ‹Print›: int = 10;
        ";

        var diagnostics = $@"
            'Print' is a reserved keyword and cannot be used as an identifier.
        ";

        AssertDiagnostics(text, diagnostics);
    }

    [Fact]
    internal void Binder_VariableDeclaration_AlreadyDeclared()
    {
        var text = @"
            let x: int = 10;
            let y: int = 100;
            {
                let ‹x›: int = 10;
            }
            let ‹x›: int = 5;
        ";

        var diagnostics = @"
            'x' is already declared in the current scope.
            'x' is already declared in the current scope.
        ";

        AssertDiagnostics(text, diagnostics);
    }

    [Fact]
    internal void Binder_VariableDeclaration_VoidType()
    {
        var text = @"
            let a: ‹void› = 10;
        ";

        var diagnostics = $@"
            A variable cannot be declared with the type <void>.
        ";

        AssertDiagnostics(text, diagnostics);
    }

    [Fact]
    internal void Binder_VariableDeclaration_VoidReturnType()
    {
        var text = @"
            let a: int = ‹Print(""21"")›;
        ";

        var diagnostics = @$"
            The expression is not expected to have a return type of <void>.
        ";

        AssertDiagnostics(text, diagnostics);
    }

    [Fact]
    internal void Binder_VariableDeclaration_IncorrectType()
    {
        var text = @"
            let a: ‹number› = false;
        ";

        var diagnostics = @"
            'number' is not a valid type name.
        ";

        AssertDiagnostics(text, diagnostics);
    }

    [Fact]
    internal void Binder_VariableDeclaration_CannotConvertType()
    {
        var text = @"
            class Test() {}

            let a: Test = ‹10.2›;
        ";

        var diagnostics = @$"
            Cannot convert expression type from <double> to <Test>.
        ";

        AssertDiagnostics(text, diagnostics);
    }

    [Fact]
    internal void Binder_VariableDeclaration_CannotConvertTypeImplicitly()
    {
        var text = @"
            let a: int = ‹""Flintstone""›;
        ";

        var diagnostics = @$"
            Cannot convert expression type from <string> to <int>. An explicit conversion exists. Are you missing a cast?
        ";

        AssertDiagnostics(text, diagnostics);
    }
    #endregion Variable Declaration

    #region Variable Expression    
    [Fact]
    internal void Binder_NameExpression_UndefinedVariable1()
    {
        var text = @"
            let x: int = 10;
            {
                x = 10;
                x * ‹z›;
            }
        ";

        var diagnostics = @"
            The expression does not represent a valid variable.
        ";

        AssertDiagnostics(text, diagnostics);
    }

    [Fact]
    internal void Binder_NameExpression_UndefinedVariable2()
    {
        var text = @"
            let x: int = 10;
            {
                x = 10;
                ‹y› = x * 2;
            }
        ";

        var diagnostics = @"
            The expression does not represent a valid variable.
        ";

        AssertDiagnostics(text, diagnostics);
    }

    [Fact]
    internal void Binder_NameExpression_UndefinedVariable3()
    {
        var text = @"
            function add(a: int, b: int): int
            {
                return a + b;
            }
            ‹add› = 10;
        ";

        var diagnostics = @"
            The expression does not represent a valid variable.
        ";

        AssertDiagnostics(text, diagnostics);
    }
    #endregion Variable Expression

    #region Assignment Expression
    [Fact]
    internal void Binder_AssignmentExpression_InvalidAssignee()
    {
        var text = @"
            ‹10› = 12;
        ";

        var diagnostics = @$"
            The expression does not represent a valid assignee.
        ";

        AssertDiagnostics(text, diagnostics);
    }

    [Fact]
    internal void Binder_AssignmentExpression_CannotAssign()
    {
        var text = @"
            const x: int = 10;
            x ‹=› 12;
        ";

        var diagnostics = @$"
            Variable 'x' is read only and cannot be assigned to.
        ";

        AssertDiagnostics(text, diagnostics);
    }

    [Fact]
    internal void Binder_AssignmentExpression_CannotConvert()
    {
        var text = @"
            let x: int = 10;
            x = ‹""Flintstone""›;
        ";

        var diagnostics = @$"
            Cannot convert expression type from <string> to <int>. An explicit conversion exists. Are you missing a cast?
        ";

        AssertDiagnostics(text, diagnostics);
    }

    [Fact]
    internal void Binder_AssignmentExpression_CannotConvertTypeImplicitly()
    {
        var text = @"
            let a: int = 20;
            a = ‹""10""›;
        ";

        var diagnostics = @$"
            Cannot convert expression type from <string> to <int>. An explicit conversion exists. Are you missing a cast?
        ";

        AssertDiagnostics(text, diagnostics);
    }
    #endregion Assignment Expression

    #region Computation Operation
    [Fact]
    internal void Binder_UnaryExpression_UndefinedUnaryOperator()
    {
        var text = @"
            ‹+›false;
        ";

        var diagnostics = @$"
            Unary operator '+' is not defined for type <bool>.
        ";

        AssertDiagnostics(text, diagnostics);
    }

    [Fact]
    internal void Binder_BinaryExpression_UndefinedBinaryOperator()
    {
        var text = @"
            2 ‹*› false;
        ";

        var diagnostics = @$"
            Binary operator '*' is not defined for types <int> and <bool>.
        ";

        AssertDiagnostics(text, diagnostics);
    }
    #endregion Computation Operation

    #region Blocks & Loops
    [Fact]
    internal void Binder_IfStatement_IncorrectConditionType1()
    {
        var text = @"
            let a: int = 10;
            if (‹""Flintstone""›)
            {
                a = 20;
            }
        ";

        var diagnostics = @$"
            Cannot convert expression type from <string> to <bool>. An explicit conversion exists. Are you missing a cast?
        ";

        AssertDiagnostics(text, diagnostics);
    }

    [Fact]
    internal void Binder_IfStatement_IncorrectConditionType2()
    {
        var text = @"
            let a: int = 10;
            if (false)
            {
                a = 20;
            }
            else if (‹""Flintstone""›)
            {
                a = 30;
            }
        ";

        var diagnostics = @$"
            Cannot convert expression type from <string> to <bool>. An explicit conversion exists. Are you missing a cast?
        ";

        AssertDiagnostics(text, diagnostics);
    }

    [Fact]
    internal void Binder_WhileStatement_IncorrectConditionType()
    {
        var text = @"
            let a: int = 10;
            while (‹""Flintstone""›)
            {
                a = 20;
            }
        ";

        var diagnostics = @$"
            Cannot convert expression type from <string> to <bool>. An explicit conversion exists. Are you missing a cast?
        ";

        AssertDiagnostics(text, diagnostics);
    }

    [Fact]
    internal void Binder_ForStatement_IncorrectRangeType()
    {
        var text = @"
            let a: int = 10;
            let b: string = ""Flintstone"";
            for x = 1 to ‹b›
            {
                a = 20;
            }
        ";

        var diagnostics = @$"
            Cannot convert expression type from <string> to <int>. An explicit conversion exists. Are you missing a cast?
        ";

        AssertDiagnostics(text, diagnostics);
    }

    [Fact]
    internal void Binder_IfStatement_IncorrectStatementStart1()
    {
        var text = @"
            let a: int = 10;
            ‹if› (true)
                a = 20;
        ";

        var diagnostics = @$"
            The 'if' statement body must be enclosed in a block.
        ";

        AssertDiagnostics(text, diagnostics);
    }

    [Fact]
    internal void Binder_IfStatement_IncorrectStatementStart2()
    {
        var text = @"
            let a: int = 10;
            if (false)
            {
                a = 20;
            }
            ‹else if› (true)
                a = 30;
        ";

        var diagnostics = @$"
            The 'else if' statement body must be enclosed in a block.
        ";

        AssertDiagnostics(text, diagnostics);
    }

    [Fact]
    internal void Binder_IfStatement_IncorrectStatementStart3()
    {
        var text = @"
            let a: int = 10;
            if (true)
            {
                a = 20;
            }
            ‹else›
                a = 30;
        ";

        var diagnostics = @$"
            The 'else' statement body must be enclosed in a block.
        ";

        AssertDiagnostics(text, diagnostics);
    }

    [Fact]
    internal void Binder_WhileStatement_IncorrectStatementStart()
    {
        var text = @"
            let a: int = 10;
            ‹while› (true)
                a = 20;
        ";

        var diagnostics = @$"
            The 'while' statement body must be enclosed in a block.
        ";

        AssertDiagnostics(text, diagnostics);
    }

    [Fact]
    internal void Binder_ForStatement_IncorrectStatementStart()
    {
        var text = @"
            let a: int = 10;
            ‹for› x = 1 to 10
                a = 20;
        ";

        var diagnostics = @$"
            The 'for' statement body must be enclosed in a block.
        ";

        AssertDiagnostics(text, diagnostics);
    }

    [Fact]
    internal void Binder_ForStatement_MissingName()
    {
        var text = @"
            let a: int = 10;
            ‹for› ‹=› 1 to 10
            {
                a = 20;
            }
        ";

        var diagnostics = @$"
            Variable name cannot be empty.
            Unexpected token <EqualsToken>. Expected <IdentifierToken>.
        ";

        AssertDiagnostics(text, diagnostics);
    }

    [Fact]
    internal void Binder_ContinueStatement_InvalidCall()
    {
        var text = @"
            ‹continue›;
        ";

        var diagnostics = @$"
            The 'continue' keyword must be used within a loop body.
        ";

        AssertDiagnostics(text, diagnostics);
    }

    [Fact]
    internal void Binder_BreakStatement_InvalidCall()
    {
        var text = @"
            ‹break›;
        ";

        var diagnostics = @$"
            The 'break' keyword must be used within a loop body.
        ";

        AssertDiagnostics(text, diagnostics);
    }
    #endregion Blocks & Loops

    #region Arrays
    [Fact]
    internal void Binder_Array_CannotApplyingIndexing1()
    {
        var text = @"
            let a: int = 2;
            let b: int = a‹[0]›[1][2];
        ";

        var diagnostics = @$"
            Cannot apply indexing on type <int>.
        ";

        AssertDiagnostics(text, diagnostics);
    }

    [Fact]
    internal void Binder_Array_CannotApplyingIndexing2()
    {
        var text = @"
            let a: int[][] = [[1, 2], [2, 3]];
            let b: int = a[0][1]‹[2]›;
        ";

        var diagnostics = @$"
            Cannot apply indexing on type <int>.
        ";

        AssertDiagnostics(text, diagnostics);
    }

    [Fact]
    internal void Binder_Array_IndexNotANumber()
    {
        var text = @"
            let a: int[][] = [[1, 2], [2, 3]];

            let index: string = ""1"";
            let b: int = a[0][‹index›];
        ";

        var diagnostics = @$"
            Index expression must return be an integer.
        ";

        AssertDiagnostics(text, diagnostics);
    }
    #endregion Arrays

    #region Import
    [Fact]
    internal void Binder_ImportDeclaration_MissingModuleName()
    {
        var text = @"
            ‹import› ‹from› "".\\..\\Support\\Line.fl"";
        ";

        var diagnostics = @$"
            Module name cannot be empty.
            Unexpected token <FromKeyword>. Expected <IdentifierToken>.
            
        ";

        AssertDiagnostics(text, diagnostics, inFile: true);
    }

    [Fact]
    internal void Binder_ImportDeclaration_MissingVariableName()
    {
        var text = @"
            import Point from "".\\..\\Support\\Point.fl"" ‹as›‹;›
        ";

        var diagnostics = @$"
            Variable name cannot be empty.
            Unexpected token <EndOfLineToken>. Expected <IdentifierToken>.
        ";

        AssertDiagnostics(text, diagnostics, inFile: true);
    }

    [Fact]
    internal void Binder_ImportDeclaration_MissingPath()
    {
        var text = @"
            import Test ‹from›‹;›
        ";

        var diagnostics = @$"
            Import file path cannot be empty.
            Unexpected token <EndOfLineToken>. Expected <StringToken>.
        ";

        AssertDiagnostics(text, diagnostics, inFile: true);
    }

    [Fact]
    internal void Binder_ImportDeclaration_FileNotFound()
    {
        var text = @"
            import Test from ‹""FileNotFound.fl""›;
        ";

        var diagnostics = @$"
            Could not find the import file: 'D:\Programming\FlintstoneCompiler\Source\FTests\CodeAnalysis\Diagnostics\Code\FileNotFound.fl'.
        ";

        AssertDiagnostics(text, diagnostics, inFile: true);
    }

    [Fact]
    internal void Binder_ImportDeclaration_InvalidImportVariable()
    {
        var text = @"
            import ‹SetSupport› from "".\\..\\Support\\Support.fl"";
        ";

        var diagnostics = @$"
            Could not find the symbol 'SetSupport' in the file located at 'D:\Programming\FlintstoneCompiler\Source\FTests\CodeAnalysis\Diagnostics\Support\Support.fl'.
        ";

        AssertDiagnostics(text, diagnostics, inFile: true);
    }

    [Fact]
    internal void Binder_ImportDeclaration_LoopFound()
    {
        var text = @"
            import ‹LoopTester› from "".\\..\\Support\\LoopTester.fl"";

            export Tester: int = 10;
        ";

        var diagnostics = "The imports in the following files are creating a loop: \nD:\\Programming\\FlintstoneCompiler\\Source\\FTests\\CodeAnalysis\\Diagnostics\\Code\\Tester.fl\nD:\\Programming\\FlintstoneCompiler\\Source\\FTests\\CodeAnalysis\\Diagnostics\\Support\\LoopTester.fl";

        AssertDiagnostics(text, diagnostics, inFile: true, singleLine: true);
    }
    #endregion Import

    #region Property Declaration
    [Fact]
    internal void Binder_PropertyDeclaration_MissingName()
    {
        var text = @"
            ‹export› ‹:› int = 10;
        ";

        var diagnostics = @$"
            Property name cannot be empty.
            Unexpected token <ColonToken>. Expected <IdentifierToken>.
        ";

        AssertDiagnostics(text, diagnostics);
    }

    [Fact]
    internal void Binder_PropertyDeclaration_InvalidName()
    {
        var text = @"
            export ‹int›: int = 10;
        ";

        var diagnostics = @$"
            'int' is a reserved keyword and cannot be used as an identifier.
        ";

        AssertDiagnostics(text, diagnostics);
    }

    [Fact]
    internal void Binder_PropertyDeclaration_AlreadyDeclared()
    {
        var text = @"
            export X: int = 10;
            export Y: int = 20;
            export ‹X›: int = 30;
        ";

        var diagnostics = @$"
            'X' is already declared in the current scope.
        ";

        AssertDiagnostics(text, diagnostics);
    }

    [Fact]
    internal void Binder_PropertyDeclaration_VoidType()
    {
        var text = @"
            export A: ‹void› = 10;
          ";

        var diagnostics = @$"
            A property cannot be declared with the type <void>.
        ";

        AssertDiagnostics(text, diagnostics);
    }

    [Fact]
    internal void Binder_PropertyDeclaration_VoidReturnType()
    {
        var text = @"
            export X: int = ‹Print(""21"")›;
          ";

        var diagnostics = @$"
            The expression is not expected to have a return type of <void>.
        ";

        AssertDiagnostics(text, diagnostics);
    }

    [Fact]
    internal void Binder_PropertyDeclaration_IncorrectType()
    {
        var text = @"
            export A: ‹number› = false;
          ";

        var diagnostics = @$"
            'number' is not a valid type name.
        ";

        AssertDiagnostics(text, diagnostics);
    }

    [Fact]
    internal void Binder_PropertyDeclaration_CannotConvert()
    {
        var text = @"
            class Test() {}
            
            export A: Test = ‹10.2›;
        ";

        var diagnostics = @$"
            Cannot convert expression type from <double> to <Test>.
        ";

        AssertDiagnostics(text, diagnostics);
    }

    [Fact]
    internal void Binder_PropertyDeclaration_CannotConvertImplicitly()
    {
        var text = @"
            export A: int = ‹""Flintstone""›;
          ";

        var diagnostics = @$"
            Cannot convert expression type from <string> to <int>. An explicit conversion exists. Are you missing a cast?
        ";

        AssertDiagnostics(text, diagnostics);
    }
    #endregion Property Declaration

    #region Function Declaration
    [Fact]
    internal void Binder_FunctionDeclaration_MissingName()
    {
        var text = @"
            ‹function›‹(›) { return; }
        ";

        var diagnostics = @$"
            Function name cannot be empty.
            Unexpected token <OpenParenthesisToken>. Expected <IdentifierToken>.
        ";

        AssertDiagnostics(text, diagnostics);
    }

    [Fact]
    internal void Binder_FunctionDeclaration_InvalidName()
    {
        var text = @"
            function ‹int›() { return; }
        ";

        var diagnostics = @$"
            'int' is a reserved keyword and cannot be used as an identifier.
        ";

        AssertDiagnostics(text, diagnostics);
    }

    [Fact]
    internal void Binder_FunctionDeclaration_AlreadyDeclared()
    {
        var text = @"
            let Add: int = 20;
            function ‹Add›() { return; }
        ";

        var diagnostics = @$"
            'Add' is already declared in the current scope.
        ";

        AssertDiagnostics(text, diagnostics);
    }

    [Fact]
    internal void Binder_FunctionDeclaration_InvalidType()
    {
        var text = @"
            function Add(): ‹number› { return 2; }
        ";

        var diagnostics = @$"
            'number' is not a valid type name.
        ";

        AssertDiagnostics(text, diagnostics);
    }

    [Fact]
    internal void Binder_FunctionDeclaration_ParameterMissingName()
    {
        var text = @"
            function Add(‹:› ‹int›) { return; }
        ";

        var diagnostics = @$"
             Unexpected token <ColonToken>. Expected <IdentifierToken>.
             Parameter name cannot be empty.
        ";

        AssertDiagnostics(text, diagnostics);
    }

    [Fact]
    internal void Binder_FunctionDeclaration_ParameterInvalidName()
    {
        var text = @"
            function Add(‹string›: int, a: int): int { return string + a; }
        ";

        var diagnostics = @$"
            'string' is a reserved keyword and cannot be used as an identifier.
        ";

        AssertDiagnostics(text, diagnostics);
    }

    [Fact]
    internal void Binder_FunctionDeclaration_ParameterAlreadyDeclared()
    {
        var text = @"
            function Add(a: int, ‹a›: int) {}
        ";

        var diagnostics = @$"
            A parameter with the name 'a' has already been declared.
        ";

        AssertDiagnostics(text, diagnostics);
    }

    [Fact]
    internal void Binder_FunctionDeclaration_ParameterVoidType()
    {
        var text = @"
            function Add(‹a: void›) {}
        ";

        var diagnostics = @$"
            A parameter cannot be declared with the type <void>.
        ";

        AssertDiagnostics(text, diagnostics);
    }

    [Fact]
    internal void Binder_FunctionDeclaration_ParameterInvalidType()
    {
        var text = @"
            function Add(a: ‹Point›) {}
        ";

        var diagnostics = @$"
           'Point' is not a valid type name.
        ";

        AssertDiagnostics(text, diagnostics);
    }

    [Fact]
    internal void Binder_FunctionDeclaration_ParameterMultipleErrors()
    {
        var text = @"
            function Add(a: int, ‹a›: int, ‹a›: int, ‹bool›: int) {}
        ";

        var diagnostics = @$"
            A parameter with the name 'a' has already been declared.
            A parameter with the name 'a' has already been declared.
            'bool' is a reserved keyword and cannot be used as an identifier.
        ";

        AssertDiagnostics(text, diagnostics);
    }

    [Fact]
    internal void Binder_FunctionDeclaration_IncorrectFunctionStart()
    {
        var text = @"
            function ‹Add›(a: int, b: int): int
                return a + b;
        ";

        var diagnostics = @$"
            Function body must be enclosed in a block.
        ";

        AssertDiagnostics(text, diagnostics);
    }
    #endregion Function Declaration

    #region Function Return
    [Fact]
    internal void Binder_ReturnStatement_InvalidCall()
    {
        var text = @"
            ‹return›;
        ";

        var diagnostics = @$"
            'return' must be called within a function.
        ";

        AssertDiagnostics(text, diagnostics);
    }

    [Fact]
    internal void Binder_ReturnStatement_InvalidExpression()
    {
        var text = @"
            function Add(a: int, b: int)
            {   
                return ‹a + b›;
            }
        ";

        var diagnostics = @$"
            Function 'Add' does not return a value. The return keyword must not be followed by an expression.
        ";

        AssertDiagnostics(text, diagnostics);
    }

    [Fact]
    internal void Binder_ReturnStatement_MissingExpression()
    {
        var text = @"
            function ‹Add›(a: int, b: int): int
            {   
                ‹return›;
            }
        ";

        var diagnostics = @$"
            Not all code paths return a valid value.
            Function 'Add' is expected to return a value.
        ";

        AssertDiagnostics(text, diagnostics);
    }

    [Fact]
    internal void Binder_ReturnStatement_InvalidType()
    {
        var text = @"
            function ‹Add›(a: int, b: int): int
            {   
                return ‹""Flintstone""›;
            }
        ";

        var diagnostics = @$"
            Not all code paths return a valid value.
            Function 'Add' is expected to return a value of type <int> but is returning a value of type <string>.
        ";

        AssertDiagnostics(text, diagnostics);
    }

    [Fact]
    internal void Binder_ReturnStatement_NoReturn()
    {
        var text = @"
            function ‹Add›(a: int, b: int): int
            {}
        ";

        var diagnostics = @$"
            Not all code paths return a valid value.
        ";

        AssertDiagnostics(text, diagnostics);
    }

    [Fact]
    internal void Binder_ReturnStatement_NoAllPathsReturn()
    {
        var text = @"
            function ‹Difference›(a: int, b: int): int
            {
                if (a > b)
                {
                    return a - b;
                }
                else if (a < b)
                {
                    return a - b;
                }
            }
        ";

        var diagnostics = @$"
            Not all code paths return a valid value.
        ";

        AssertDiagnostics(text, diagnostics);
    }
    #endregion Function Return

    #region Function Call
    [Fact]
    internal void Binder_CallExpression_FunctionNotDefined1()
    {
        var text = @"
            ‹PrintLine›();
        ";

        var diagnostics = @$"
            The expression does not represent a valid function.
        ";

        AssertDiagnostics(text, diagnostics);
    }

    [Fact]
    internal void Binder_CallExpression_FunctionNotDefined2()
    {
        var text = @"
            let sum: int = 0;
            ‹sum›();
        ";

        var diagnostics = @$"
            The expression does not represent a valid function.
        ";

        AssertDiagnostics(text, diagnostics);
    }

    [Fact]
    internal void Binder_CallExpression_InvalidArgument()
    {
        var text = @"
            function Add(a: int, b: int) : int { return a + b; }
            Add(‹x›, 2);
        ";

        var diagnostics = @$"
            The expression does not represent a valid variable.
        ";

        AssertDiagnostics(text, diagnostics);
    }

    [Fact]
    internal void Binder_CallExpression_IncorrectArgumentCount_FewerArgument()
    {
        var text = @"
            function Add(a: int, b: int) : int { return a + b; }
            Add(1‹)›;
        ";

        var diagnostics = @$"
            Function 'Add' requires [2] argument(s) but was given [1] argument(s).
        ";

        AssertDiagnostics(text, diagnostics);
    }

    [Fact]
    internal void Binder_CallExpression_IncorrectArgumentCount_AdditionalArguments()
    {
        var text = @"
            Print(1, ‹2, 3, 4›);
        ";

        var diagnostics = @$"
            Function 'Print' requires [1] argument(s) but was given [4] argument(s).
        ";

        AssertDiagnostics(text, diagnostics);
    }

    [Fact]
    internal void Binder_CallExpression_IncorrectArgumentType()
    {
        var text = @"
            Random(‹""2""›);
        ";

        var diagnostics = @$"
            Parameter 'max' expects an argument of type <int> but was given an argument of type <string>.
        ";

        AssertDiagnostics(text, diagnostics);
    }
    #endregion Function Call

    #region Class Declaration
    [Fact]
    internal void Binder_ClassDeclaration_MissingName()
    {
        var text = @"
            ‹class›‹(›) {}
        ";

        var diagnostics = @$"
            Class name cannot be empty.
            Unexpected token <OpenParenthesisToken>. Expected <IdentifierToken>.
        ";

        AssertDiagnostics(text, diagnostics);
    }

    [Fact]
    internal void Binder_ClassDeclaration_InvalidName()
    {
        var text = @"
            class ‹int›() {}
        ";

        var diagnostics = @$"
            'int' is a reserved keyword and cannot be used as an identifier.
        ";

        AssertDiagnostics(text, diagnostics);
    }

    [Fact]
    internal void Binder_ClassDeclaration_AlreadyDeclared()
    {
        var text = @"
            let Point: int = 20;
            class ‹Point›() {}
        ";

        var diagnostics = @$"
            'Point' is already declared in the current scope.
        ";

        AssertDiagnostics(text, diagnostics);
    }

    [Fact]
    internal void Binder_ClassDeclaration_ParameterMissingName()
    {
        var text = @"
            class Point(‹:› ‹int›) {}
        ";

        var diagnostics = @$"
             Unexpected token <ColonToken>. Expected <IdentifierToken>.
             Parameter name cannot be empty.
        ";

        AssertDiagnostics(text, diagnostics);
    }

    [Fact]
    internal void Binder_ClassDeclaration_ParameterInvalidName()
    {
        var text = @"
            class Point(‹string›: int, a: int) {}
        ";

        var diagnostics = @$"
            'string' is a reserved keyword and cannot be used as an identifier.
        ";

        AssertDiagnostics(text, diagnostics);
    }

    [Fact]
    internal void Binder_ClassDeclaration_ParameterAlreadyDeclared()
    {
        var text = @"
            class Point(a: int, ‹a›: int) {}
        ";

        var diagnostics = @$"
            A parameter with the name 'a' has already been declared.
        ";

        AssertDiagnostics(text, diagnostics);
    }

    [Fact]
    internal void Binder_ClassDeclaration_ParameterVoidType()
    {
        var text = @"
            class Point(‹a: void›) {}
        ";

        var diagnostics = @$"
            A parameter cannot be declared with the type <void>.
        ";

        AssertDiagnostics(text, diagnostics);
    }

    [Fact]
    internal void Binder_ClassDeclaration_ParameterInvalidType()
    {
        var text = @"
            class Line(a: ‹Point›) {}
        ";

        var diagnostics = @$"
           'Point' is not a valid type name.
        ";

        AssertDiagnostics(text, diagnostics);
    }

    [Fact]
    internal void Binder_ClassDeclaration_ParameterMultipleErrors()
    {
        var text = @"
            class Point(a: int, ‹a›: int, ‹a›: int, ‹bool›: int) {}
        ";

        var diagnostics = @$"
            A parameter with the name 'a' has already been declared.
            A parameter with the name 'a' has already been declared.
            'bool' is a reserved keyword and cannot be used as an identifier.
        ";

        AssertDiagnostics(text, diagnostics);
    }

    [Fact]
    internal void Binder_ClassDeclaration_IncorrectClassStart()
    {
        var text = @"
            class ‹Point›(a: int, b: int)
                let A: int = a;
        ";

        var diagnostics = @$"
            Class body must be enclosed in a block.
        ";

        AssertDiagnostics(text, diagnostics);
    }

    [Fact]
    internal void Binder_ClassDeclaration_IncorrectClassEnd()
    {
        var text = @"
            class ‹Point›(a: int, b: int)
            {
                let A: int = a;
        ";

        var diagnostics = @$"
            Class body must be enclosed in a block.
        ";

        AssertDiagnostics(text, diagnostics);
    }
    #endregion Class Declaration

    #region Class Initialization
    [Fact]
    internal void Binder_NewObjectExpression_ClassNotDefined1()
    {
        var text = @"
            let a = new ‹Print›();
        ";

        var diagnostics = @$"
            The expression does not represent a valid class.
        ";

        AssertDiagnostics(text, diagnostics);
    }

    [Fact]
    internal void Binder_NewObjectExpression_ClassNotDefined2()
    {
        var text = @"
            let sum: int = 0;
            let a = new ‹sum›();
        ";

        var diagnostics = @$"
            The expression does not represent a valid class.
        ";

        AssertDiagnostics(text, diagnostics);
    }

    [Fact]
    internal void Binder_NewObjectExpression_InvalidParameter()
    {
        var text = @"
            class Point(a: int, b: int) {}
            let point: Point = new Point(‹x›, 2);
        ";

        var diagnostics = @$"
            The expression does not represent a valid variable.
        ";

        AssertDiagnostics(text, diagnostics);
    }

    [Fact]
    internal void Binder_NewObjectExpression_IncorrectArgumentCount_FewerArguments()
    {
        var text = @"
            class Point(a: int, b: int) {}
            let point: Point = new Point(1‹)›;
        ";

        var diagnostics = @$"
            Class 'Point' requires [2] argument(s) but was given [1] argument(s).
        ";

        AssertDiagnostics(text, diagnostics);
    }

    [Fact]
    internal void Binder_NewObjectExpression_IncorrectArgumentCount_AdditionalArguments()
    {
        var text = @"
            class Point(a: int, b: int) {}
            let point: Point = new Point(1, 2, ‹3, 4›);
        ";

        var diagnostics = @$"
            Class 'Point' requires [2] argument(s) but was given [4] argument(s).
        ";

        AssertDiagnostics(text, diagnostics);
    }

    [Fact]
    internal void Binder_NewObjectExpression_IncorrectArgumentType()
    {
        var text = @"
            class Point(a: int, b: int) {}
            let point: Point = new Point(1, ‹""2""›);
        ";

        var diagnostics = @$"
            Parameter 'b' expects an argument of type <int> but was given an argument of type <string>.
        ";

        AssertDiagnostics(text, diagnostics);
    }
    #endregion Class Initialization

    #region Class Member
    [Fact]
    internal void Binder_AccessExpression_InvalidMember1()
    {
        var text = @"
            class Point(x: int, y: int) 
            {
                export X: int = x;
                export Y: int = y;

                export function Distance(other: Point): double
                {
                    return (((x - other.x) ^ 2) + ((y - other.y) ^ 2)) ^ 0.5;
                }
            }

            let point: Point = new ‹Point›.X(2, 2);
        ";

        var diagnostics = @$"
            The expression does not represent a valid variable.
        ";

        AssertDiagnostics(text, diagnostics);
    }

    [Fact]
    internal void Binder_AccessExpression_InvalidMember2()
    {
        var text = @"
            class Point(x: int, y: int) 
            {
                export X: int = x;
                export Y: int = y;

                export function Distance(other: Point): double
                {
                    return (((x - other.x) ^ 2) + ((y - other.y) ^ 2)) ^ 0.5;
                }
            }

            let point: Point = new Point(2, 2);
            Print(point.‹A›);
        ";

        var diagnostics = @$"
            'A' is not a property defined in the class 'Point'.
        ";

        AssertDiagnostics(text, diagnostics);
    }

    [Fact]
    internal void Binder_AccessExpression_InvalidMemberType1()
    {
        var text = @"
            class Point(x: int, y: int) 
            {
                export X: int = x;
                export Y: int = y;

                export function Distance(other: Point): double
                {
                    return (((x - other.x) ^ 2) + ((y - other.y) ^ 2)) ^ 0.5;
                }
            }

            let point: Point = new Point(2, 2);
            Print(point.‹X›());
        ";

        var diagnostics = @$"
            'X' is not a function defined in the class 'Point'.
        ";

        AssertDiagnostics(text, diagnostics);
    }

    [Fact]
    internal void Binder_AccessExpression_InvalidMemberType2()
    {
        var text = @"
            class Point(x: int, y: int) 
            {
                export X: int = x;
                export Y: int = y;

                export function Distance(other: Point): double
                {
                    return (((x - other.x) ^ 2) + ((y - other.y) ^ 2)) ^ 0.5;
                }
            }

            let pointA: Point = new Point(0, 0);
            let pointB: Point = new pointA.‹X›(2, 2);
        ";

        var diagnostics = @$"
            'X' is not a nested class defined in the class 'Point'.
        ";

        AssertDiagnostics(text, diagnostics);
    }
    
    [Fact]
    internal void Binder_AccessExpression_InvalidMemberExpression1()
    {
        var text = @"
            class Point(x: int, y: int) 
            {
                export X: int = x;
                export Y: int = y;

                export function Distance(other: Point): double
                {
                    return (((x - other.x) ^ 2) + ((y - other.y) ^ 2)) ^ 0.5;
                }
            }

            let point: Point = new Point(2, 2);
            Print(point.‹false›.X);
        ";

        var diagnostics = @$"
            Invalid member expression.
        ";

        AssertDiagnostics(text, diagnostics);
    }

    [Fact]
    internal void Binder_AccessExpression_InvalidMemberExpression2()
    {
        var text = @"
            class Point(x: int, y: int) 
            {
                export X: int = x;
                export Y: int = y;

                export function Distance(other: Point): double
                {
                    return (((x - other.x) ^ 2) + ((y - other.y) ^ 2)) ^ 0.5;
                }
            }

            let point: Point = new Point(2, 2);
            Print(point.‹""Y""›.X);
        ";

        var diagnostics = @$"
            Invalid member expression.
        ";

        AssertDiagnostics(text, diagnostics);
    }

    [Fact]
    internal void Binder_AccessExpression_InvalidMemberExpression3()
    {
        var text = @"
            class Point(x: int, y: int) 
            {
                export X: int = x;
                export Y: int = y;

                export function Distance(other: Point): double
                {
                    return (((x - other.x) ^ 2) + ((y - other.y) ^ 2)) ^ 0.5;
                }
            }

            let point: Point = new Point(2, 2);
            Print(point.‹10.2›.X);
        ";

        var diagnostics = @$"
            Invalid member expression.
        ";

        AssertDiagnostics(text, diagnostics);
    }

    [Fact]
    internal void Binder_AccessExpression_NotExported1()
    {
        var text = @"
            class Point(x: int, y: int) 
            {
                export X: int = x;
                export Y: int = y;

                export function Distance(other: Point): double
                {
                    return (((x - other.x) ^ 2) + ((y - other.y) ^ 2)) ^ 0.5;
                }
            }

            let point: Point = new Point(2, 2);
            Print(point.‹x›);
        ";

        var diagnostics = @$"
            The property 'x' is not defined as an exported member.
        ";

        AssertDiagnostics(text, diagnostics);
    }

    [Fact]
    internal void Binder_AccessExpression_NotExported2()
    {
        var text = @"
            class Test1(x: int) { export X = x; }
            class Test2(x: Test1) { function GetTest1(): Test1 { return x; } }
            class Test3(x: Test2) { export function GetTest2(): Test2 { return x; } }

            let test1: Test1 = new Test1(10);
            let test2: Test2 = new Test2(test1);
            let test3: Test3 = new Test3(test2);
            
            Print(test3.GetTest2().‹GetTest1›().X);
        ";

        var diagnostics = @$"
            The function 'GetTest1' is not defined as an exported member.
        ";

        AssertDiagnostics(text, diagnostics);
    }
    #endregion Class Member

    private static void AssertDiagnostics(string text, string diagnosticText, bool inFile = false,
        bool singleLine = false)
    {
        var annotatedText = AnnotatedText.Parse(text);
        var expectedDiagnostics = singleLine ? [diagnosticText] : AnnotatedText.UnIndentLines(diagnosticText);

        if (annotatedText.TextSpans.Length != expectedDiagnostics.Length)
        {
            throw new Exception("Must mark as many spans as there are expected diagnostics.");
        }

        SyntaxTree tree;
        if (inFile)
        {
            var path = Path.GetFullPath(filePath);
            File.AppendAllText(path, annotatedText.Text);

            tree = SyntaxTree.Execute(path);

            File.Delete(path);
            File.Create(path).Close();
        }
        else
        {
            tree = SyntaxTree.Parse(annotatedText.Text);
        }

        var interpreter = new Interpreter(tree);
        var result = interpreter.Interpret(isTest: true);
        var diagnostics = result.Diagnostics.Sort(static (x, y) => x.Location.Span.CompareTo(y.Location.Span));

        Assert.Equal(expectedDiagnostics.Length, diagnostics.Length);

        for (var i = 0; i < expectedDiagnostics.Length; i++)
        {
            var expectedMessage = expectedDiagnostics[i];
            var actualMessage = diagnostics[i].Message;

            Assert.Equal(expectedMessage, actualMessage);

            var expectedSpan = annotatedText.TextSpans[i];
            var actualSpan = diagnostics[i].Location.Span;

            Assert.Equal(expectedSpan, actualSpan);
        }
    }
}