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
            {
                return _statement;
            }

            if (Components.Length == 0)
            {
                _statement = new BoundBlockStatement([]);
            }
            else
            {
                var statementComponent = (BoundStatementComponent)Components.Single(x => x is BoundStatementComponent);
                _statement = (BoundBlockStatement)statementComponent.Statement;
            }

            return _statement;
        }
    }

    public ImmutableDictionary<string, BoundPropertyComponent> PropertyComponents
    {
        get
        {
            if (_propertyComponents != null)
            {
                return _propertyComponents;
            }

            _propertyComponents = Components.OfType<BoundPropertyComponent>()
                .ToImmutableDictionary(x => x.Property.Name);

            return _propertyComponents;
        }
    }

    public ImmutableDictionary<string, BoundFunctionComponent> FunctionComponents
    {
        get
        {
            if (_functionComponents != null)
            {
                return _functionComponents;
            }

            _functionComponents = Components.OfType<BoundFunctionComponent>()
                .ToImmutableDictionary(x => x.Function.Name);
            return _functionComponents;
        }
    }

    public ImmutableDictionary<string, BoundClassComponent> ClassComponents
    {
        get
        {
            if (_classComponents != null)
            {
                return _classComponents;
            }

            _classComponents = Components.OfType<BoundClassComponent>()
                .ToImmutableDictionary(x => x.Class.Name);
            return _classComponents;
        }
    }

    public ImmutableDictionary<string, BoundImportComponent> ImportComponents
    {
        get
        {
            if (_importComponents != null)
            {
                return _importComponents;
            }

            _importComponents = Components.OfType<BoundImportComponent>()
                .ToImmutableDictionary(x => x.Import.Name);

            return _importComponents;
        }
    }
}