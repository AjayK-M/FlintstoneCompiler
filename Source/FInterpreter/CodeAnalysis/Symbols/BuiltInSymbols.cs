using System.Reflection;

namespace FInterpreter.CodeAnalysis.Symbols;

internal abstract class BuiltInSymbols<BuiltIn, Symbol>
{
    public static IEnumerable<Symbol> GetAll()
    {
        return typeof(BuiltIn).GetFields(BindingFlags.Public | BindingFlags.Static)
                              .Where(static field => field.FieldType.IsAssignableTo(typeof(Symbol)))
                              .Select(static field => field.GetValue(null))
                              .Cast<Symbol>();
    }
}