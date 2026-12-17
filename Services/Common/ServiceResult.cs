namespace VetKlinik.Services.Common;

/// <summary>Servis katmanı işlemlerinin standart sonuç modeli.</summary>
public class ServiceResult
{
    public bool Succeeded { get; protected set; }
    public string? ErrorMessage { get; protected set; }
    public string? SuccessMessage { get; protected set; }

    public static ServiceResult Ok(string? successMessage = null) =>
        new() { Succeeded = true, SuccessMessage = successMessage };

    public static ServiceResult Fail(string errorMessage) =>
        new() { Succeeded = false, ErrorMessage = errorMessage };
}

public class ServiceResult<T> : ServiceResult
{
    public T? Data { get; private set; }

    public static ServiceResult<T> Ok(T data, string? successMessage = null) =>
        new() { Succeeded = true, Data = data, SuccessMessage = successMessage };

    public new static ServiceResult<T> Fail(string errorMessage) =>
        new() { Succeeded = false, ErrorMessage = errorMessage };
}
