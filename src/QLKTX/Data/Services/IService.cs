using QLKTX.Models.Entities;

namespace QLKTX.Data.Services;

public interface IService<T, TDto, TCreateDto, TUpdateDto> where T : BaseEntity
{
    Task<Result<TDto>> GetByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<Result<PagedResult<TDto>>> GetPagedAsync(
        int page, int pageSize, string? search = null,
        Dictionary<string, object?>? filters = null,
        string? sortBy = null, bool sortDesc = false,
        CancellationToken cancellationToken = default);
    Task<Result<TDto>> CreateAsync(TCreateDto dto, int createdBy, CancellationToken cancellationToken = default);
    Task<Result<TDto>> UpdateAsync(int id, TUpdateDto dto, int updatedBy, CancellationToken cancellationToken = default);
    Task<Result> DeleteAsync(int id, int deletedBy, CancellationToken cancellationToken = default);
    Task<Result> ActivateAsync(int id, bool activate, int updatedBy, CancellationToken cancellationToken = default);
}

public class Result<T>
{
    public bool IsSuccess { get; private set; }
    public T? Value { get; private set; }
    public Error? Error { get; private set; }

    private Result(T value) { IsSuccess = true; Value = value; }
    private Result(Error error) { IsSuccess = false; Error = error; }

    public static Result<T> Success(T value) => new(value);
    public static Result<T> Failure(Error error) => new(error);

    public TResult Match<TResult>(Func<T, TResult> onSuccess, Func<Error, TResult> onFailure)
        => IsSuccess ? onSuccess(Value!) : onFailure(Error!);
}

public class Result : Result<object>
{
    private Result() : base(null!) { }
    private Result(Error error) : base(error) { }

    public new static Result Success() => new();
    public new static Result Failure(Error error) => new(error);
}

public class Error
{
    public string Code { get; }
    public string Message { get; }
    public object? Metadata { get; }

    public Error(string code, string message, object? metadata = null)
    {
        Code = code;
        Message = message;
        Metadata = metadata;
    }

    public static Error Validation(string message, object? metadata = null) => new("ValidationError", message, metadata);
    public static Error NotFound(string resource, int id) => new("NotFound", $"{resource} with id {id} not found");
    public static Error Conflict(string message) => new("Conflict", message);
    public static Error Unauthorized(string message = "Unauthorized") => new("Unauthorized", message);
    public static Error Forbidden(string message = "Forbidden") => new("Forbidden", message);
    public static Error Internal(string message) => new("InternalError", message);
}

public class PagedResult<T>
{
    public IReadOnlyList<T> Items { get; set; } = Array.Empty<T>();
    public int TotalCount { get; set; }
    public int Page { get; set; }
    public int PageSize { get; set; }
    public int TotalPages => (int)Math.Ceiling((double)TotalCount / PageSize);
    public bool HasPrevious => Page > 1;
    public bool HasNext => Page < TotalPages;
}