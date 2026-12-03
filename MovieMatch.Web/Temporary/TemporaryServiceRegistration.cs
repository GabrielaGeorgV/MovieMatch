// ВРЕМЕННО. Регистрира измислените услуги, за да могат страниците да ги получат.
// В Program.cs има ЕДИН ред, който извиква този метод. Махни го заедно с папката Temporary.

namespace MovieMatch.Web.Temporary;

public static class TemporaryServiceRegistration
{
    public static IServiceCollection AddTemporarySampleServices(this IServiceCollection services)
    {
        // Singleton: едно общо „хранилище“ за всички посетители, докато сайтът работи.
        services.AddSingleton<SampleStore>();

        // Scoped: по едно копие на услугата за всеки посетител, за да знае кой е влязъл.
        services.AddScoped<SampleMovieService>();
        services.AddScoped<IMovieService>(sp => sp.GetRequiredService<SampleMovieService>());
        services.AddScoped<ILookupService>(sp => sp.GetRequiredService<SampleMovieService>());
        services.AddScoped<IRatingService>(sp => sp.GetRequiredService<SampleMovieService>());
        services.AddScoped<IReviewService>(sp => sp.GetRequiredService<SampleMovieService>());
        services.AddScoped<IListService>(sp => sp.GetRequiredService<SampleMovieService>());
        services.AddScoped<IPreferenceService>(sp => sp.GetRequiredService<SampleMovieService>());
        services.AddScoped<IRecommendationService>(sp => sp.GetRequiredService<SampleMovieService>());
        services.AddScoped<IGenreService>(sp => sp.GetRequiredService<SampleMovieService>());

        services.AddScoped<IAccountService, SampleAccountService>();
        services.AddScoped<IImportService, SampleImportService>();
        return services;
    }
}
