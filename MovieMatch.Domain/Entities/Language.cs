namespace MovieMatch.Domain.Entities;

public class Language
{
    public int Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public ICollection<MovieLanguage> MovieLanguages { get; set; }
        = new List<MovieLanguage>();
}
