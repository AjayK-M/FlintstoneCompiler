using System.Collections.Immutable;

namespace FInterpreter.CodeAnalysis.Binding;

internal sealed class BoundRootComponent(ImmutableArray<BoundComponent> components)
: BoundComponent
{
    private BoundBlockStatement? _statement = null;
    private ImmutableDictionary<string, BoundImportComponent>? _importComponents = null;
    private ImmutableDictionary<string, BoundClassComponent>? _classComponents = null;
    private ImmutableDictionary<string, BoundFunctionComponent>? _functionComponents = null;
    private ImmutableDictionary<string, BoundPropertyComponent>? _propertyComponents = null;

    public override BoundNodeKind Kind => BoundNodeKind.RootComponent;

    public ImmutableArray<BoundComponent> Components { get; } = components;

    public BoundBlockStatement Statement
    {
        get
        {
            if (_statement != null)
                return _statement;

            if (Components.Length == 0)
            {
                _statement = new BoundBlockStatement([]);
            }
            else
            {
                var statementComponent = Components.OfType<BoundStatementComponent>().Single();
                _statement = (BoundBlockStatement)statementComponent.Statement;
            }

            return _statement;
        }
    }

    public ImmutableDictionary<string, BoundPropertyComponent> PropertyComponents
    {
        get
        {
            return _propertyComponents ??= Components
                .OfType<BoundPropertyComponent>()
                .ToImmutableDictionary(static x => x.Property.Name);
        }
    }

    public ImmutableDictionary<string, BoundFunctionComponent> FunctionComponents
    {
        get
        {
            return _functionComponents ??= Components
                .OfType<BoundFunctionComponent>()
                .ToImmutableDictionary(static x => x.Function.Name);
        }
    }

    public ImmutableDictionary<string, BoundClassComponent> ClassComponents
    {
        get
        {
            return _classComponents ??= Components
                .OfType<BoundClassComponent>()
                .ToImmutableDictionary(static x => x.Class.Name);
        }
    }

    public ImmutableDictionary<string, BoundImportComponent> ImportComponents
    {
        get
        {
            return _importComponents ??= Components
                .OfType<BoundImportComponent>()
                .ToImmutableDictionary(static x => x.Import.Name);
        }
    }
}