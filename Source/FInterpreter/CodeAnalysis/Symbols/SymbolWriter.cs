using FInterpreter.CodeAnalysis.IO;
using FInterpreter.CodeAnalysis.Syntax;

namespace FInterpreter.CodeAnalysis.Symbols;

/// <summary>
/// Provides extension methods for writing symbols to a <see cref="TextWriter"/>.
/// </summary>
internal static class SymbolWriter
{
    /// <summary>
    /// Writes the symbol to the specified <see cref="TextWriter"/>.
    /// </summary>
    /// <param name="symbol">The symbol to write.</param>
    /// <param name="textWriter">The text writer to write to.</param>
    public static void WriteTo(this Symbol symbol, TextWriter textWriter)
    {
        switch (symbol)
        {
            case TypeSymbol typeSymbol:
                WriteTypeSymbol(typeSymbol, textWriter);
                break;
            case ImportSymbol importSymbol:
                WriteImportSymbol(importSymbol, textWriter);
                break;
            case GlobalVariableSymbol globalVariableSymbol:
                WriteGlobalVariableSymbol(globalVariableSymbol, textWriter);
                break;
            case LocalVariableSymbol localVariableSymbol:
                WriteLocalVariableSymbol(localVariableSymbol, textWriter);
                break;
            case VariableSymbol propertyVariable when symbol.Kind == SymbolKind.PropertyVariable:
                WritePropertyVariable(propertyVariable, textWriter);
                break;
            case ParameterVariableSymbol parameterVariableSymbol:
                WriteParameterSymbol(parameterVariableSymbol, textWriter);
                break;
            case FunctionSymbol functionSymbol:
                WriteFunctionSymbol(functionSymbol, textWriter);
                break;
            case ClassSymbol classSymbol:
                WriteClassSymbol(classSymbol, textWriter);
                break;
        }
    }

    /// <summary>
    /// Writes a <see cref="TypeSymbol"/> to the specified <see cref="TextWriter"/>.
    /// </summary>
    /// <param name="symbol">The type symbol to write.</param>
    /// <param name="textWriter">The text writer to write to.</param>
    private static void WriteTypeSymbol(TypeSymbol symbol, TextWriter textWriter)
    {
        if (symbol is ArrayTypeSymbol arrayType)
        {
            textWriter.WriteIdentifier(arrayType.Type.Name);
            for (int i = 0; i < arrayType.Dimension; i++)
            {
                textWriter.WriteIdentifier(SyntaxFacts.GetText(SyntaxKind.OpenSquareBracketToken));
                textWriter.WriteIdentifier(SyntaxFacts.GetText(SyntaxKind.CloseSquareBracketToken));
            }
        }
        else
        {
            textWriter.WriteIdentifier(symbol.Name);
        }
    }

    /// <summary>
    /// Writes an <see cref="ImportSymbol"/> to the specified <see cref="TextWriter"/>.
    /// </summary>
    /// <param name="symbol">The import symbol to write.</param>
    /// <param name="textWriter">The text writer to write to.</param>
    private static void WriteImportSymbol(ImportSymbol symbol, TextWriter textWriter)
    {
        textWriter.WriteKeyword(SyntaxFacts.GetText(SyntaxKind.ImportKeyword));
        textWriter.WriteSpace();
        textWriter.WriteIdentifier(symbol.Name);
        textWriter.WriteSpace();
        textWriter.WriteKeyword(SyntaxFacts.GetText(SyntaxKind.FromKeyword));
        textWriter.WriteSpace();
        textWriter.WriteString(symbol.Path);
    }

    /// <summary>
    /// Writes a <see cref="VariableSymbol"/> to the specified <see cref="TextWriter"/>.
    /// </summary>
    /// <param name="symbol">The variable symbol to write.</param>
    /// <param name="textWriter">The text writer to write to.</param>
    private static void WriteVariable(VariableSymbol symbol, TextWriter textWriter)
    {
        textWriter.WriteIdentifier(symbol.Name);
        textWriter.WritePunctuation(SyntaxFacts.GetText(SyntaxKind.ColonToken));
        textWriter.WriteSpace();
        symbol.Type.WriteTo(textWriter);
    }

    /// <summary>
    /// Writes a <see cref="GlobalVariableSymbol"/> to the specified <see cref="TextWriter"/>.
    /// </summary>
    /// <param name="symbol">The global variable symbol to write.</param>
    /// <param name="textWriter">The text writer to write to.</param>
    private static void WriteGlobalVariableSymbol(GlobalVariableSymbol symbol, TextWriter textWriter)
    {
        var keyword = symbol.ReadOnly
            ? SyntaxFacts.GetText(SyntaxKind.LetKeyword)
            : SyntaxFacts.GetText(SyntaxKind.ConstKeyword);
        textWriter.WriteKeyword(keyword);
        textWriter.WriteSpace();
        WriteVariable(symbol, textWriter);
    }

    /// <summary>
    /// Writes a <see cref="LocalVariableSymbol"/> to the specified <see cref="TextWriter"/>.
    /// </summary>
    /// <param name="symbol">The local variable symbol to write.</param>
    /// <param name="textWriter">The text writer to write to.</param>
    private static void WriteLocalVariableSymbol(LocalVariableSymbol symbol, TextWriter textWriter)
    {
        var keyword = symbol.ReadOnly
            ? SyntaxFacts.GetText(SyntaxKind.LetKeyword)
            : SyntaxFacts.GetText(SyntaxKind.ConstKeyword);
        textWriter.WriteKeyword(keyword);
        textWriter.WriteSpace();
        WriteVariable(symbol, textWriter);
    }

    /// <summary>
    /// Writes a property <see cref="VariableSymbol"/> to the specified <see cref="TextWriter"/>.
    /// </summary>
    /// <param name="symbol">The property variable symbol to write.</param>
    /// <param name="textWriter">The text writer to write to.</param>
    private static void WritePropertyVariable(VariableSymbol symbol, TextWriter textWriter)
    {
        textWriter.WriteKeyword(SyntaxFacts.GetText(SyntaxKind.ExportKeyword));
        textWriter.WriteSpace();
        WriteVariable(symbol, textWriter);
    }

    /// <summary>
    /// Writes a <see cref="ParameterVariableSymbol"/> to the specified <see cref="TextWriter"/>.
    /// </summary>
    /// <param name="symbol">The parameter variable symbol to write.</param>
    /// <param name="textWriter">The text writer to write to.</param>
    private static void WriteParameterSymbol(ParameterVariableSymbol symbol, TextWriter textWriter) =>
        WriteVariable(symbol, textWriter);

    /// <summary>
    /// Writes a <see cref="FunctionSymbol"/> to the specified <see cref="TextWriter"/>.
    /// </summary>
    /// <param name="symbol">The function symbol to write.</param>
    /// <param name="textWriter">The text writer to write to.</param>
    private static void WriteFunctionSymbol(FunctionSymbol symbol, TextWriter textWriter)
    {
        textWriter.WriteKeyword(SyntaxFacts.GetText(SyntaxKind.FunctionKeyword));
        textWriter.WriteSpace();
        textWriter.WriteIdentifier(symbol.Name);
        WriteParameters(symbol, textWriter);
        if (symbol.Type != BuiltInTypes.Void)
        {
            textWriter.WritePunctuation(SyntaxFacts.GetText(SyntaxKind.ColonToken));
            textWriter.WriteSpace();
            symbol.Type.WriteTo(textWriter);
        }
    }

    /// <summary>
    /// Writes a <see cref="ClassSymbol"/> to the specified <see cref="TextWriter"/>.
    /// </summary>
    /// <param name="symbol">The class symbol to write.</param>
    /// <param name="textWriter">The text writer to write to.</param>
    private static void WriteClassSymbol(ClassSymbol symbol, TextWriter textWriter)
    {
        textWriter.WriteKeyword(SyntaxFacts.GetText(SyntaxKind.ClassKeyword));
        textWriter.WriteSpace();
        textWriter.WriteIdentifier(symbol.Name);
        WriteParameters(symbol, textWriter);
    }

    /// <summary>
    /// Writes the parameters of a <see cref="IParameterizableSymbol"/> to the specified <see cref="TextWriter"/>.
    /// </summary>
    /// <param name="symbol">The parameterizable symbol whose parameters to write.</param>
    /// <param name="textWriter">The text writer to write to.</param>
    private static void WriteParameters(IParameterizableSymbol symbol, TextWriter textWriter)
    {
        textWriter.WritePunctuation(SyntaxFacts.GetText(SyntaxKind.OpenParenthesisToken));
        for (int i = 0; i < symbol.Parameters.Length; i++)
        {
            var parameter = symbol.Parameters[i];
            parameter.WriteTo(textWriter);

            if (i != symbol.Parameters.Length - 1)
            {
                textWriter.WritePunctuation(SyntaxFacts.GetText(SyntaxKind.CommaToken));
                textWriter.WriteSpace();
            }
        }
        textWriter.WritePunctuation(SyntaxFacts.GetText(SyntaxKind.CloseParenthesisToken));
    }
}
