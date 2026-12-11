namespace Domain.helpers;

public class Result
{
    public bool IsSuccess { get; }
    public bool IsFailure => !IsSuccess;
    public Error? Error { get; }

    protected Result(bool isSuccess, Error? error)
    {
        if (isSuccess && error is not null)
            throw new ArgumentException(
                "Successful result cannot contain an error.");

        if (!isSuccess && error is null)
            throw new ArgumentException(
                "Failed result must contain an error.");

        IsSuccess = isSuccess;
        Error = error;
    }
    public static Result Ok()
    {
        return new Result(true, null);
    }
    public static Result Fail(Error error)
    {
        return new Result(false, error);
    }
}