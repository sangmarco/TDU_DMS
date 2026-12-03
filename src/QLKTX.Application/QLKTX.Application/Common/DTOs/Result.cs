namespace QLKTX.Application.Common.DTOs;

public class Result
{
    public bool IsSuccess { get; protected set; }
    public string? Error { get; protected set; }
    public string? ErrorCode { get; protected set; }

    protected Result(bool isSuccess, string? error = null, string? errorCode = null)
    {
        IsSuccess = isSuccess;
        Error = error;
        ErrorCode = errorCode;
    }

    public static Result Success() => new(true);
    public static Result Failure(string error, string? errorCode = null) => new(false, error, errorCode);
}

public class Result<T> : Result
{
    public T? Value { get; private set; }

    private Result(T value) : base(true)
    {
        Value = value;
    }

    private Result(string error, string? errorCode = null) : base(false, error, errorCode)
    {
    }

    public static Result<T> Success(T value) => new(value);
    public static new Result<T> Failure(string error, string? errorCode = null) => new(error, errorCode);
}