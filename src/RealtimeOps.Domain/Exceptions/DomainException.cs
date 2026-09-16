namespace RealtimeOps.Domain.Exceptions;

public class DomainException : Exception
{
    public DomainException(string message) : base(message) { }
}

public class InvalidIncidentTransitionException : DomainException
{
    public InvalidIncidentTransitionException(string from, string to)
        : base($"Cannot transition incident from '{from}' to '{to}'.") { }
}

public class InvalidRunbookStepTransitionException : DomainException
{
    public InvalidRunbookStepTransitionException(string from, string to)
        : base($"Cannot transition runbook step from '{from}' to '{to}'.") { }
}

public class InvalidTaskTransitionException : DomainException
{
    public InvalidTaskTransitionException(string from, string to)
        : base($"Cannot transition task from '{from}' to '{to}'.") { }
}
