// ВРЕМЕННО. Остана само типът за примерните жанрове и езици в SampleData.cs.
// Всичко останало вече ползва истинските услуги от MovieMatch.Application.

namespace MovieMatch.Web.Temporary;

/// <summary>Жанр или език в примерните данни.</summary>
public sealed record LookupItem(int Id, string Name);
