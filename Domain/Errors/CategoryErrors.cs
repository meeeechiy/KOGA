using Domain.helpers;

namespace Domain.Errors;

public static class CategoryErrors
{
    public static readonly Error InvalidIndex = new Error("Index", "Категория не найдена.", ErrorType.Validation);
    public static readonly Error InvalidName = new Error("Name", "Категория не найдена.", ErrorType.Validation);
}