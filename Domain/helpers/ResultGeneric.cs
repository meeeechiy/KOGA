namespace Domain.helpers;

public sealed class Result<T> : Result
{
    private readonly T? _value;

    private Result(T value) : base(true, null)
    {
        _value = value;
    }

    private Result(Error error) : base(false, error)
    {
    }

    public T Value => IsFailure ? throw new InvalidOperationException(Error!.Message) : _value!;

    public static Result<T> Ok(T value)
    {
        return new Result<T>(value);
    }

    public new static Result<T> Fail(Error error)
    {
        return new Result<T>(error);
    }

    public Result<TOut> Map<TOut>(Func<T, TOut> map)
    {
        if (IsFailure)
        {
            return Result<TOut>.Fail(Error!);
        }

        return Result<TOut>.Ok(map(Value));
    }
}