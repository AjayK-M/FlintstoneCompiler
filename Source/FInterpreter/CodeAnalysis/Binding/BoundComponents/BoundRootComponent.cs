using System.Collections.Immutable;

namespace FInterpreter.CodeAnalysis.Binding;

internal sealed class BoundRootComponent(ImmutableArray<BoundComponent> components, string path)
: BoundComponent
{
    private BoundBlockStatement? _statement = null;
    private ImmutableDictionary<string, BoundImportComponent>? _importComponents = null;
    private ImmutableDictionary<string, BoundClassComponent>? _classComponents = null;
    private ImmutableDictionary<string, BoundFunctionComponent>? _functionComponents = null;
    private ImmutableDictionary<string, BoundPropertyComponent>? _propertyComponents = null;

    public override BoundNodeKind Kind => BoundNodeKind.RootComponent;

    public ImmutableArray<BoundComponent> Components { get; } = components;
    public string Path { get; } = path;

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

            _propertyComponents = Components.Where(x => x is BoundPropertyComponent)
                .Cast<BoundPropertyComponent>()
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

            _functionComponents = Components.Where(x => x is BoundFunctionComponent)
                .Cast<BoundFunctionComponent>()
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

            _classComponents = Components.Where(x => x is BoundClassComponent)
                .Cast<BoundClassComponent>()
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

            _importComponents = Components.Where(x => x is BoundImportComponent)
                .Cast<BoundImportComponent>()
                .ToImmutableDictionary(x => x.ImportVariable.Name);

            return _importComponents;
        }
    }
}