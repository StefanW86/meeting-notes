using MeetingNotes.Core;
using MeetingNotes.Core.Abstractions;
using MeetingNotes.Core.OpenAi;
using MeetingNotes.Platform;
using Microsoft.Extensions.DependencyInjection;

namespace MeetingNotes.App.Composition;

public static class OpenAiServices
{
    public static IServiceCollection AddOpenAiServices(this IServiceCollection services) => services
        .AddSingleton<IApiKeyStore>(_ => new ApiKeyStore(Environment.GetEnvironmentVariable(AppEnvironment.ProfileVariable)))
        .AddSingleton<IOpenAiClient>(sp => new OpenAiClient(
            sp.GetRequiredService<AppEnvironment>().OpenAiBaseUrl, sp.GetRequiredService<IApiKeyStore>(), timeout: null));
}
