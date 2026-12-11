using Domain.helpers;

namespace Domain.Errors;

public static class CategoryErrors
{
    public static readonly Error InvalidIndex = new Error("Category.Index", "Категория не найдена.", ErrorType.Validation);
    public static readonly Error InvalidName = new Error("Category.Name", "Категория не найдена.", ErrorType.Validation);
}