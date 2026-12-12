using Domain.helpers;

namespace Application.Services;

public static class FeedErrors
{
    public static readonly Error EmptyCategories =
        Error.Validation("Feed.Empty", "Выбери хотя бы одну категорию");
}