namespace FInterpreter.CodeAnalysis;

public class MissingTreeException : Exception
{
    public MissingTreeException(string message)
    : base(message)
    {
    }

    public MissingTreeException(string message, Exception innerException)
    : base(message, innerException)
    {
    }
}

public class MissingScopeException : Exception
{
    public MissingScopeException(string message)
    : base(message)
    {
    }

    public MissingScopeException(string message, Exception innerException)
    : base(message, innerException)
    {
    }
}

public class MissingProgramException : Exception
{
    public MissingProgramException(string message)
    : base(message)
    {
    }

    public MissingProgramException(string message, Exception innerException)
    : base(message, innerException)
    {
    }
}

public class MissingEvaluatorException : Exception
{
    public MissingEvaluatorException(string message)
    : base(message)
    {
    }

    public MissingEvaluatorException(string message, Exception innerException)
    : base(message, innerException)
    {
    }
}