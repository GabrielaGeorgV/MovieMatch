// ВРЕМЕННО. Регистрира пълненето на празната база с примерни филми (само в Development).
// В Program.cs има ЕДИН ред, който извиква този метод: builder.Services.AddTemporarySampleServices();
// Махни го заедно с папката Temporary, ако екипът реши да няма примерни филми.
//
// Класът е в namespace Microsoft.Extensions.DependencyInjection нарочно: така Program.cs не се нуждае
// от "using MovieMatch.Web.Temporary" и временните имена не се бъркат с истинските от MovieMatch.Application.

using MovieMatch.Web.Temporary;

namespace Microsoft.Extensions.DependencyInjection;

public static class TemporaryServiceRegistration
{
    public static IServiceCollection AddTemporarySampleServices(this IServiceCollection services)
    {
        // При стартиране пълни ПРАЗНАТА база с примерни филми (само в Development).
        services.AddHostedService<SampleDatabaseSeeder>();

        return services;
    }
}
