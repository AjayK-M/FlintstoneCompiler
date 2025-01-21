
using FInterpreter.CodeAnalysis.IO;
using FInterpreter.CodeAnalysis.Syntax;

namespace FInterpreter.CodeAnalysis.Symbols;

internal static class SymbolWriter
{
    public static void WriteTo(this Symbol symbol, TextWriter textWriter)
    {
        switch (symbol.Kind)
        {
            case SymbolKind.Type:
                WriteTypeSymbol((TypeSymbol)symbol, textWriter);
                break;
            case SymbolKind.ImportVariable:
                WriteImportVariableSymbol((ImportVariableSymbol)symbol, textWriter);
                break;
            case SymbolKind.GlobalVariable:
                WriteGlobalVariableSymbol((GlobalVariableSymbol)symbol, textWriter);
                break;
            case SymbolKind.LocalVariable:
                WriteLocalVariableSymbol((LocalVariableSymbol)symbol, textWriter);
                break;
            case SymbolKind.PropertyVariable:
                WritePropertyVariable((VariableSymbol)symbol, textWriter);
                break;
            case SymbolKind.ParameterVariable:
                WriteParameterSymbol((ParameterVariableSymbol)symbol, textWriter);
                break;
            case SymbolKind.Function:
                WriteFunctionSymbol((FunctionSymbol)symbol, textWriter);
                break;
            case SymbolKind.Class:
                WriteClassSymbol((ClassSymbol)symbol, textWriter);
                break;
        }
    }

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

    private static void WriteVariable(VariableSymbol symbol, TextWriter textWriter)
    {
        textWriter.WriteIdentifier(symbol.Name);
        textWriter.WritePunctuation(SyntaxFacts.GetText(SyntaxKind.ColonToken));
        textWriter.WriteSpace();
        symbol.Type.WriteTo(textWriter);
    }

    private static void WriteImportVariableSymbol(ImportVariableSymbol symbol, TextWriter textWriter)
    {
        textWriter.WriteKeyword(SyntaxFacts.GetText(SyntaxKind.ImportKeyword));
        textWriter.WriteSpace();
        textWriter.WriteIdentifier(symbol.Name);
        textWriter.WriteSpace();
        textWriter.WriteKeyword(SyntaxFacts.GetText(SyntaxKind.FromKeyword));
        textWriter.WriteSpace();
        textWriter.WriteString(symbol.Path);
    }

    private static void WriteGlobalVariableSymbol(GlobalVariableSymbol symbol, TextWriter textWriter)
    {
        var letString = SyntaxFacts.GetText(SyntaxKind.LetKeyword);
        var constString = SyntaxFacts.GetText(SyntaxKind.ConstKeyword); 
        textWriter.WriteKeyword(symbol.ReadOnly ? letString : constString);
        textWriter.WriteSpace();
        WriteVariable(symbol, textWriter);
    }

    private static void WriteLocalVariableSymbol(LocalVariableSymbol symbol, TextWriter textWriter)
    {
        var letString = SyntaxFacts.GetText(SyntaxKind.LetKeyword);
        var constString = SyntaxFacts.GetText(SyntaxKind.ConstKeyword); 
        textWriter.WriteKeyword(symbol.ReadOnly ? letString : constString);
        textWriter.WriteSpace();
        WriteVariable(symbol, textWriter);
    }

    private static void WritePropertyVariable(VariableSymbol symbol, TextWriter textWriter)
    {
        textWriter.WriteKeyword(SyntaxFacts.GetText(SyntaxKind.ExportKeyword));
        textWriter.WriteSpace();
        WriteVariable(symbol, textWriter);
    }

    private static void WriteParameterSymbol(ParameterVariableSymbol symbol, TextWriter textWriter)
    {
        WriteVariable(symbol, textWriter);
    }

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

    private static void WriteClassSymbol(ClassSymbol symbol, TextWriter textWriter)
    {
        textWriter.WriteKeyword(SyntaxFacts.GetText(SyntaxKind.ClassKeyword));
        textWriter.WriteSpace();
        textWriter.WriteIdentifier(symbol.Name);
        WriteParameters(symbol, textWriter);
    }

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
