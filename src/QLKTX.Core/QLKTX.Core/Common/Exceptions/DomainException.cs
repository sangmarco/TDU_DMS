namespace QLKTX.Core.Common.Exceptions;

public abstract class DomainException : Exception
{
    public string ErrorCode { get; }

    protected DomainException(string errorCode, string message) : base(message)
    {
        ErrorCode = errorCode;
    }
}

public class EntityNotFoundException : DomainException
{
    public EntityNotFoundException(string entityName, object id)
        : base("ENTITY_NOT_FOUND", $"{entityName} with id {id} not found") { }
}

public class BusinessRuleViolationException : DomainException
{
    public BusinessRuleViolationException(string errorCode, string message)
        : base(errorCode, message) { }
}

public class ConcurrencyException : DomainException
{
    public ConcurrencyException(string entityName, object id)
        : base("CONCURRENCY_CONFLICT", $"{entityName} with id {id} was modified by another user") { }
}

public class InvalidStateTransitionException : DomainException
{
    public InvalidStateTransitionException(string entityName, string fromState, string toState)
        : base("INVALID_STATE_TRANSITION", $"Cannot transition {entityName} from {fromState} to {toState}") { }
}