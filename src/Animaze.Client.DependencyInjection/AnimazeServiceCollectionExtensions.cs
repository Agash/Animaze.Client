using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Animaze.Client.DependencyInjection;

/// <summary>Registers the Animaze client.</summary>
public static class AnimazeServiceCollectionExtensions
{
    /// <summary>Adds one <see cref="AnimazeClient"/> for the whole application. It still has to be connected.</summary>
    /// <param name="services">The services to add it to.</param>
    /// <param name="configure">Changes the options.</param>
    /// <returns>The services.</returns>
    public static IServiceCollection AddAnimazeClient(
        this IServiceCollection services,
        Action<AnimazeClientOptions>? configure = null
    )
    {
        ArgumentNullException.ThrowIfNull(services);
        OptionsBuilder<AnimazeClientOptions> options = services.AddOptions<AnimazeClientOptions>();
        if (configure is not null)
        {
            _ = options.Configure(configure);
        }

        services.TryAddSingleton(static provider => new AnimazeClient(
            provider.GetRequiredService<IOptions<AnimazeClientOptions>>().Value,
            provider.GetService<ILogger<AnimazeClient>>()
        ));
        return services;
    }
}
