using System.Net;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using InputInspector.Core;

namespace InputInspector.App.Services;

/// <summary>A message for the user when the relay cannot take a report.</summary>
public sealed class RelayException(string message, Exception? inner = null) : Exception(message, inner);

/// <summary>
/// The family relay. It turns a report into an issue in the owner's private inbox. The program connects only here,
/// and only when the user clicks Send.
/// </summary>
public static class Relay
{
    public const string BaseUrl = "https://sensei-relay.quiet-lantern-b36d.workers.dev";

    private static readonly HttpClient Http = CreateClient();

    private static HttpClient CreateClient()
    {
        var client = new HttpClient { Timeout = TimeSpan.FromSeconds(20) };
        client.DefaultRequestHeaders.UserAgent.ParseAdd("InputInspector/1.0");
        client.DefaultRequestHeaders.Add("X-Pixel-Posse", Reports.RelayName); // the relay answers family programs only
        return client;
    }

    public static async Task SendAsync(string kind, string title, string text)
    {
        var (path, body) = Reports.Message(kind, title, text, AppData.Version);
        Log.Info("relay", $"Send {kind}");
        try
        {
            using var content = new StringContent(JsonSerializer.Serialize(body), Encoding.UTF8, "application/json");
            using var response = await Http.PostAsync(BaseUrl + path, content);
            Log.Info("relay", $"Answer {(int)response.StatusCode}");
            if (!response.IsSuccessStatusCode) throw new RelayException(response.StatusCode switch
            {
                HttpStatusCode.TooManyRequests => "Too many messages in a short time. Wait a minute and try again.",
                HttpStatusCode.BadRequest => "The relay did not accept the text. Write a bit more and try again.",
                _ => "The mailbox did not answer. Try again later.",
            });
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            throw new RelayException("Input Inspector could not reach the relay. Check your internet connection and try again.", ex);
        }
    }
}
