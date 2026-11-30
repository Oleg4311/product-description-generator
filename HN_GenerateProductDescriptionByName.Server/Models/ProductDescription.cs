namespace HN_GenerateProductDescriptionByName.Server.Models
{
    public sealed record Characteristic(string Name, string Value);

    /// <summary>Результат для одного названия товара.</summary>
    /// <param name="Query">Название, введённое пользователем.</param>
    /// <param name="Mode">"stub" - синтетические данные, "live" - настоящие сервисы.</param>
    /// <param name="Category">Категория, по характеристикам которой шёл поиск.</param>
    /// <param name="Categories">Категории-кандидаты, самая вероятная первой.</param>
    /// <param name="Characteristics">Найденные значения из одного, самого полного, источника.</param>
    /// <param name="SourceUrl">Страница, с которой взяты значения.</param>
    /// <param name="Message">Почему результат пуст.</param>
    public sealed record ProductDescription(
        string Query,
        string Mode,
        string? Category,
        IReadOnlyList<string> Categories,
        IReadOnlyList<Characteristic> Characteristics,
        string? SourceUrl,
        string? Message);
}
