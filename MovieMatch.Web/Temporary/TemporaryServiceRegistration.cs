// ВРЕМЕННО. Регистрира измислените услуги, за да могат страниците да ги получат.
// В Program.cs има ЕДИН ред, който извиква този метод. Махни го заедно с папката Temporary.

namespace MovieMatch.Web.Temporary;

public static class TemporaryServiceRegistration
{
    public static IServiceCollection AddTemporarySampleServices(this IServiceCollection services)
    {
        // Scoped: по едно копие за всеки посетител, за да знае услугата кой е влязъл.
        services.AddScoped<SampleMovieService>();
        services.AddScoped<IMovieService>(sp => sp.GetRequiredService<SampleMovieService>());
        services.AddScoped<ILookupService>(sp => sp.GetRequiredService<SampleMovieService>());
        return services;
    }
}
