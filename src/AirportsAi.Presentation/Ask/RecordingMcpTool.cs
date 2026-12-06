using System.Text.Json;
using AirportsAi.Contracts.Ask;
using Microsoft.Extensions.AI;
using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;

namespace AirportsAi.Presentation.Ask;

/// <summary>
/// An MCP tool as offered to the model, which also records each call: the arguments the model
/// chose, and what the MCP server returned, as data a page can show, and reports both as progress
/// when the question is streamed. The model gets the tool's text, or the error message when the
/// tool failed.
/// </summary>
public sealed class RecordingMcpTool(McpClientTool tool, ICollection<AskToolCall> calls, AskProgress? progress = null)
    : DelegatingAIFunction(tool)
{
    protected override async ValueTask<object?> InvokeCoreAsync(AIFunctionArguments arguments, CancellationToken cancellationToken)
    {
        var argumentsJson = JsonSerializer.SerializeToElement(new Dictionary<string, object?>(arguments));
        progress?.CallingTool(new CallingToolEvent(Name, argumentsJson));

        try
        {
            var result = await tool.CallAsync(arguments, cancellationToken: cancellationToken);
            var text = string.Concat(result.Content.OfType<TextContentBlock>().Select(block => block.Text));
            var isError = result.IsError == true;

            Record(new AskToolCall(Name, argumentsJson, isError, AsJson(text)));
            return isError ? $"Error: {text}" : text;
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            Record(new AskToolCall(Name, argumentsJson, true, JsonSerializer.SerializeToElement(ex.Message)));
            throw;
        }
    }

    private void Record(AskToolCall call)
    {
        lock (calls)
        {
            calls.Add(call);
        }

        progress?.ToolResult(call);
    }

    // Tool results are JSON text; anything else is kept as a string.
    private static JsonElement AsJson(string text)
    {
        try
        {
            return JsonDocument.Parse(text).RootElement.Clone();
        }
        catch (JsonException)
        {
            return JsonSerializer.SerializeToElement(text);
        }
    }
}
