using MeetingAssist.Core;
using MeetingAssist.Core.Abstractions;
using MeetingAssist.Core.OpenAi;
using MeetingAssist.Platform;
using Microsoft.Extensions.DependencyInjection;

namespace MeetingAssist.App.Composition;

public static class OpenAiServices
{
    public static IServiceCollection AddOpenAiServices(this IServiceCollection services) => services
        .AddSingleton<IApiKeyStore>(_ => new ApiKeyStore(Environment.GetEnvironmentVariable(AppEnvironment.ProfileVariable)))
        .AddSingleton<IOpenAiClient>(sp => new OpenAiClient(
            sp.GetRequiredService<AppEnvironment>().OpenAiBaseUrl, sp.GetRequiredService<IApiKeyStore>(), timeout: null));
}
