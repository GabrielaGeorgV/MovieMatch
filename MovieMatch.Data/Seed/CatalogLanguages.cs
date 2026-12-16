namespace MovieMatch.Data.Seed;

public static class CatalogLanguages
{
    public static readonly IReadOnlyDictionary<string, string> NamesByCode =
        new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["en"] = "Английски",
            ["bg"] = "Български",
            ["fr"] = "Френски",
            ["es"] = "Испански",
            ["ja"] = "Японски",
            ["ko"] = "Корейски",
            ["it"] = "Италиански",
            ["de"] = "Немски",
            ["ru"] = "Руски",
            ["zh"] = "Китайски",
            ["cn"] = "Китайски",
            ["pt"] = "Португалски",
            ["ro"] = "Румънски",
            ["hi"] = "Хинди",
            ["tr"] = "Турски",
            ["pl"] = "Полски",
            ["sv"] = "Шведски",
            ["da"] = "Датски",
            ["no"] = "Норвежки",
            ["nl"] = "Нидерландски",
            ["el"] = "Гръцки",
            ["ar"] = "Арабски"
        };

    public static readonly IReadOnlyList<string> Names =
        NamesByCode.Values.Distinct().ToList();
}