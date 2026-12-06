using AirportsAi.Infrastructure.Ai;
using AwesomeAssertions;
using Google.GenAI;

namespace AirportsAi.Infrastructure.Tests.Ai;

public class QuotaRefusalTests
{
    // As Google refused a call once the free tier's daily requests were used up.
    public const string DailyLimitMessage = """
        You exceeded your current quota, please check your plan and billing details.
        * Quota exceeded for metric: generativelanguage.googleapis.com/generate_content_free_tier_requests, limit: 20, model: gemini-3.8-flash
        Please retry in 14h47m21.937813542s.
        {"@type":"type.googleapis.com/google.rpc.QuotaFailure","violations":[{"quotaMetric":"generativelanguage.googleapis.com/generate_content_free_tier_requests","quotaId":"GenerateRequestsPerDayPerProjectPerModel-FreeTier","quotaValue":"20"}]}
        {"@type":"type.googleapis.com/google.rpc.RetryInfo","retryDelay":"53241s"}
        """;

    public static string PerMinuteLimitMessage(string retryDelay) => $$"""
        You exceeded your current quota, please check your plan and billing details.
        {"@type":"type.googleapis.com/google.rpc.QuotaFailure","violations":[{"quotaId":"GenerateRequestsPerMinutePerProjectPerModel-FreeTier","quotaValue":"15"}]}
        {"@type":"type.googleapis.com/google.rpc.RetryInfo","retryDelay":"{{retryDelay}}"}
        """;

    [Fact]
    public void A_Daily_Limit_Says_So_And_How_Long_To_Wait() =>
        QuotaRefusal.From(new ClientError(DailyLimitMessage, 429, "RESOURCE_EXHAUSTED", null!))
            .Should().Be(new QuotaRefusal(TimeSpan.FromSeconds(53241), IsDailyLimit: true));

    [Fact]
    public void A_Per_Minute_Limit_Is_Not_The_Daily_One() =>
        QuotaRefusal.From(new ClientError(PerMinuteLimitMessage("21.5s"), 429, "RESOURCE_EXHAUSTED", null!))
            .Should().Be(new QuotaRefusal(TimeSpan.FromSeconds(21.5), IsDailyLimit: false));

    [Fact]
    public void A_Refusal_Without_Details_Has_No_Suggested_Wait() =>
        QuotaRefusal.From(new ClientError("Too many requests.", 429, "RESOURCE_EXHAUSTED", null!))
            .Should().Be(new QuotaRefusal(null, IsDailyLimit: false));

    [Fact]
    public void Other_Failures_Are_Not_Refusals() =>
        QuotaRefusal.From(new ServerError("This model is currently experiencing high demand.", 503, "UNAVAILABLE", null!))
            .Should().BeNull();
}
