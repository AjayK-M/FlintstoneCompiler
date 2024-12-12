
using FInterpreter.CodeAnalysis.IO;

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
            case SymbolKind.Parameter:
                WriteParameterSymbol((ParameterSymbol)symbol, textWriter);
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
                textWriter.WriteIdentifier($"[]");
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
        textWriter.WritePunctuation(": ");
        symbol.Type.WriteTo(textWriter);
    }

    private static void WriteImportVariableSymbol(ImportVariableSymbol symbol, TextWriter textWriter)
    {
        textWriter.WriteKeyword("import ");
        textWriter.WriteIdentifier(symbol.Name);
        textWriter.WriteKeyword(" from ");
        textWriter.WriteString(symbol.Path);
    }

    private static void WriteGlobalVariableSymbol(GlobalVariableSymbol symbol, TextWriter textWriter)
    {
        textWriter.WriteKeyword(symbol.IsReadOnly ? "let " : "const ");
        WriteVariable(symbol, textWriter);
    }

    private static void WriteLocalVariableSymbol(LocalVariableSymbol symbol, TextWriter textWriter)
    {
        textWriter.WriteKeyword(symbol.IsReadOnly ? "let " : "const ");
        WriteVariable(symbol, textWriter);
    }

    private static void WriteParameterSymbol(ParameterSymbol symbol, TextWriter textWriter)
    {
        WriteVariable(symbol, textWriter);
    }

    private static void WriteFunctionSymbol(FunctionSymbol symbol, TextWriter textWriter)
    {
        textWriter.WriteKeyword($"function ");
        textWriter.WriteIdentifier(symbol.Name);
        WriteParameters(symbol, textWriter);
        if (symbol.Type != BuiltInTypes.Void)
        {
            textWriter.WritePunctuation(": ");
            symbol.Type.WriteTo(textWriter);
        }
    }

    private static void WriteClassSymbol(ClassSymbol symbol, TextWriter textWriter)
    {
        textWriter.WriteKeyword($"class ");
        textWriter.WriteIdentifier(symbol.Name);
        WriteParameters(symbol, textWriter);
    }

    private static void WriteParameters(IParameterizedSymbol symbol, TextWriter textWriter)
    {
        textWriter.WritePunctuation($"(");
        for (int i = 0; i < symbol.Parameters.Length; i++)
        {
            var parameter = symbol.Parameters[i];
            parameter.WriteTo(textWriter);

            if (i != symbol.Parameters.Length - 1)
            {
                textWriter.WritePunctuation(", ");
            }
        }
        textWriter.WritePunctuation($")");
    }
}
