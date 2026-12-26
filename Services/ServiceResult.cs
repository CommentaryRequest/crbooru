namespace CRbooru.Services;

public enum ServiceStatus
{
    Ok,
    NotFound,
    Invalid,
    Duplicate,
    Forbid
}

public class ServiceResult
{
    public ServiceStatus Status { get; init; }
    public string? Message { get; init; }

    public bool Success => Status == ServiceStatus.Ok;

    public static ServiceResult Ok(string? message = null)
    {
        return new ServiceResult {
            Status = ServiceStatus.Ok,
            Message = message
        };
    }

    public static ServiceResult Fail(ServiceStatus status, string? message)
    {
        return new ServiceResult {
            Status = status,
            Message = message
        };
    }
}

public class ServiceResult<T> : ServiceResult where T : notnull
{
    public T? Value { get; init; }

    public static ServiceResult<T> Ok(T value, string? message = null)
    {
        return new ServiceResult<T> {
            Status = ServiceStatus.Ok,
            Message = message,
            Value = value
        };
    }

    public new static ServiceResult<T> Fail(ServiceStatus status, string? message = null)
    {
        return new ServiceResult<T> {
            Status = status,
            Message = message,
        };
    }

    public static ServiceResult<T> Fail(ServiceStatus status, string? message, T value)
    {
        return new ServiceResult<T> {
            Status = status,
            Message = message,
            Value = value
        };
    }
}