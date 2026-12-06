using AirportsAi.Infrastructure.Ai;
using AwesomeAssertions;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace AirportsAi.Infrastructure.Tests.Ai;

/// <summary>
/// The AI model as the app's settings make it. Nothing here calls the model.
/// </summary>
public class AiModelFactoryTests
{
    [Fact]
    public void With_A_Key_And_A_Model_The_App_Gets_Gemini_Behind_The_Guard() =>
        Model(new() { [GeminiOptions.ApiKeySetting] = "test-key", ["Gemini:Model"] = "test-model" })
            .Should().BeOfType<GuardedChatClient>();

    [Fact]
    public void With_A_Fallback_Model_Calls_Overflow_From_One_Guarded_Model_To_The_Other() =>
        Model(new()
            {
                [GeminiOptions.ApiKeySetting] = "test-key",
                ["Gemini:Model"] = "test-model",
                ["Gemini:FallbackModel"] = "test-fallback-model",
            })
            .Should().BeOfType<OverflowChatClient>();

    [Fact]
    public void Without_A_Key_The_App_Gets_The_Stand_In_That_Says_So() =>
        Model(new() { ["Gemini:Model"] = "test-model" }).Should().BeOfType<NotConfiguredChatClient>();

    [Fact]
    public void A_Key_Without_A_Model_Is_A_Configuration_Error()
    {
        var create = () => Model(new() { [GeminiOptions.ApiKeySetting] = "test-key" });

        create.Should().Throw<InvalidOperationException>().WithMessage("Gemini:Model must be set.");
    }

    [Fact]
    public void The_Settings_Are_Read_From_Their_Sections()
    {
        using var services = Services(new()
        {
            [GeminiOptions.ApiKeySetting] = "test-key",
            ["Gemini:Model"] = "test-model",
            ["Gemini:RetryAttempts"] = "2",
            ["Gemini:TimeoutSeconds"] = "45",
            ["Ai:DailyCallBudget"] = "7",
        });

        var gemini = services.GetRequiredService<IOptions<GeminiOptions>>().Value;
        gemini.ApiKey.Should().Be("test-key");
        gemini.CallSettings().Attempts.Should().Be(2);
        gemini.CallSettings().TimeoutPerAttempt.Should().Be(TimeSpan.FromSeconds(45));
        services.GetRequiredService<IOptions<AiOptions>>().Value.DailyCallBudget.Should().Be(7);
    }

    [Fact]
    public void Unset_Settings_Keep_Their_Defaults()
    {
        using var services = Services(new() { ["Gemini:Model"] = "test-model" });

        services.GetRequiredService<IOptions<GeminiOptions>>().Value.CallSettings().Should().Be(AiCallSettings.Default);
        services.GetRequiredService<IOptions<AiOptions>>().Value.DailyCallBudget.Should().Be(new AiOptions().DailyCallBudget);
    }

    private static IChatClient Model(Dictionary<string, string?> settings)
    {
        using var services = Services(settings);
        return services.GetRequiredService<IChatClient>();
    }

    private static ServiceProvider Services(Dictionary<string, string?> settings)
    {
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(settings).Build();
        return new ServiceCollection().AddLogging().AddInfrastructure(configuration).BuildServiceProvider();
    }
}
