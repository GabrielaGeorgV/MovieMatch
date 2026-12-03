// ВРЕМЕННО. Регистрира измислените услуги, за да могат страниците да ги получат.
// В Program.cs има ЕДИН ред, който извиква този метод. Махни го заедно с папката Temporary.

namespace MovieMatch.Web.Temporary;

public static class TemporaryServiceRegistration
{
    public static IServiceCollection AddTemporarySampleServices(this IServiceCollection services)
    {
        services.AddSingleton<SampleMovieService>();
        services.AddSingleton<IMovieService>(sp => sp.GetRequiredService<SampleMovieService>());
        services.AddSingleton<ILookupService>(sp => sp.GetRequiredService<SampleMovieService>());
        return services;
    }
}
