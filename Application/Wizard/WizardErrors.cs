using Domain.helpers;

namespace Application.Wizard;

public static class WizardErrors
{
    public static readonly Error UnknownStep = Error.Validation("Wizard.Step", "Неизвестное поле.");
    public static readonly Error CategoryRequired = Error.Validation("Wizard.Category", "Выбери категорию.");
    public static readonly Error PhotoRequired = Error.Validation("Wizard.Photo", "Отправь фото (не файлом) или нажми «Пропустить».");
    public static readonly Error IncompleteDraft = Error.Validation("Wizard.Draft", "Черновик мероприятия заполнен не полностью.");
    public static readonly Error StepNotSkippable = Error.Validation("Wizard.NotSkippable", "Этот шаг нельзя пропустить.");

}