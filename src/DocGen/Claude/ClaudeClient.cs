using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using DocGen.Core;

namespace DocGen.Claude;

public class ClaudeClient
{
    private readonly HttpClient _httpClient;
    private readonly string _model;
    private readonly int _maxTokens;
    private readonly int _maxRetries;

    private const string ApiUrl = "https://api.anthropic.com/v1/messages";

    public ClaudeClient(string apiKey, string model = "claude-sonnet-4-20250514", int maxTokens = 4096, int maxRetries = 3)
    {
        // Validate API key
        ValidationHelper.ValidateApiKey(apiKey);

        // Validate parameters
        if (maxTokens <= 0 || maxTokens > 200000)
        {
            Logger.Warning($"Invalid maxTokens value: {maxTokens}, using default 4096", "ClaudeClient");
            maxTokens = 4096;
        }

        if (maxRetries < 0 || maxRetries > 10)
        {
            Logger.Warning($"Invalid maxRetries value: {maxRetries}, using default 3", "ClaudeClient");
            maxRetries = 3;
        }

        _model = string.IsNullOrWhiteSpace(model) ? "claude-sonnet-4-20250514" : model;
        _maxTokens = maxTokens;
        _maxRetries = maxRetries;

        _httpClient = new HttpClient();
        _httpClient.DefaultRequestHeaders.Add("x-api-key", apiKey);
        _httpClient.DefaultRequestHeaders.Add("anthropic-version", "2023-06-01");
        _httpClient.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        _httpClient.Timeout = TimeSpan.FromMinutes(2);

        Logger.Info($"ClaudeClient initialized - Model: {_model}, MaxTokens: {_maxTokens}", "ClaudeClient");
    }

    public async Task<string> SendMessageAsync(string prompt)
    {
        // Validate prompt
        try
        {
            ValidationHelper.ValidatePromptLength(prompt, "Claude API prompt");
        }
        catch (Exception ex)
        {
            Logger.Error("Prompt validation failed", "ClaudeClient", ex);
            throw;
        }

        Logger.Debug($"Sending message to Claude API - Prompt length: {prompt.Length} chars", "ClaudeClient");

        var request = new ClaudeRequest
        {
            Model = _model,
            MaxTokens = _maxTokens,
            Messages = new List<ClaudeMessage>
            {
                new() { Role = "user", Content = prompt }
            }
        };

        string json;
        try
        {
            json = JsonSerializer.Serialize(request, new JsonSerializerOptions
            {
                PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
                DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
            });
        }
        catch (Exception ex)
        {
            Logger.Error("Failed to serialize request", "ClaudeClient", ex);
            throw new Exception("Failed to serialize API request", ex);
        }

        var content = new StringContent(json, Encoding.UTF8, "application/json");
        Exception? lastException = null;

        for (int attempt = 1; attempt <= _maxRetries; attempt++)
        {
            try
            {
                Logger.Debug($"API call attempt {attempt}/{_maxRetries}", "ClaudeClient");
                var response = await _httpClient.PostAsync(ApiUrl, content);
                var responseBody = await response.Content.ReadAsStringAsync();

                if (response.IsSuccessStatusCode)
                {
                    Logger.Debug("API call successful", "ClaudeClient");

                    var claudeResponse = JsonSerializer.Deserialize<ClaudeResponse>(responseBody, new JsonSerializerOptions
                    {
                        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower
                    });

                    if (claudeResponse?.Content == null || claudeResponse.Content.Count == 0)
                    {
                        Logger.Error("Empty response from Claude API", "ClaudeClient");
                        throw new Exception("Empty response from Claude API");
                    }

                    Logger.Info($"API response received - Tokens: Input={claudeResponse.Usage?.InputTokens}, Output={claudeResponse.Usage?.OutputTokens}", "ClaudeClient");
                    return claudeResponse.Content[0].Text;
                }

                // Handle rate limiting
                if ((int)response.StatusCode == 429)
                {
                    var waitTime = GetRetryAfterSeconds(response) ?? (attempt * 10);
                    Console.WriteLine($"\n  Rate limited. Waiting {waitTime}s before retry {attempt}/{_maxRetries}...");
                    Logger.Warning($"Rate limited - waiting {waitTime}s", "ClaudeClient");
                    await Task.Delay(TimeSpan.FromSeconds(waitTime));
                    continue;
                }

                // Handle overloaded
                if ((int)response.StatusCode == 529)
                {
                    var waitTime = attempt * 15;
                    Console.WriteLine($"\n  API overloaded. Waiting {waitTime}s before retry {attempt}/{_maxRetries}...");
                    Logger.Warning($"API overloaded - waiting {waitTime}s", "ClaudeClient");
                    await Task.Delay(TimeSpan.FromSeconds(waitTime));
                    continue;
                }

                // Other errors
                Logger.Error($"Claude API error ({response.StatusCode}): {responseBody}", "ClaudeClient");
                throw new Exception($"Claude API error ({response.StatusCode}): {responseBody}");
            }
            catch (TaskCanceledException ex)
            {
                lastException = new Exception($"Request timed out (attempt {attempt}/{_maxRetries})", ex);
                Logger.Warning($"Request timeout on attempt {attempt}", "ClaudeClient");
                if (attempt < _maxRetries)
                {
                    Console.WriteLine($"\n  Timeout. Retrying {attempt}/{_maxRetries}...");
                    await Task.Delay(TimeSpan.FromSeconds(5));
                }
            }
            catch (HttpRequestException ex)
            {
                lastException = ex;
                Logger.Warning($"Network error on attempt {attempt}: {ex.Message}", "ClaudeClient");
                if (attempt < _maxRetries)
                {
                    Console.WriteLine($"\n  Network error. Retrying {attempt}/{_maxRetries}...");
                    await Task.Delay(TimeSpan.FromSeconds(5));
                }
            }
        }

        Logger.Error("All retry attempts failed", "ClaudeClient", lastException);
        throw lastException ?? new Exception("Failed to get response from Claude API");
    }

    public async Task<T> SendMessageAsync<T>(string prompt) where T : class
    {
        var response = await SendMessageAsync(prompt);
        var jsonContent = ExtractJson(response);

        try
        {
            var result = JsonSerializer.Deserialize<T>(jsonContent, new JsonSerializerOptions
            {
                PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
                PropertyNameCaseInsensitive = true
            });

            return result ?? throw new Exception("Failed to deserialize response");
        }
        catch (JsonException ex)
        {
            throw new Exception($"Failed to parse Claude response as JSON: {ex.Message}\nResponse: {response}");
        }
    }

    private static int? GetRetryAfterSeconds(HttpResponseMessage response)
    {
        if (response.Headers.TryGetValues("retry-after", out var values))
        {
            var value = values.FirstOrDefault();
            if (int.TryParse(value, out var seconds))
            {
                return seconds;
            }
        }
        return null;
    }

    private static string ExtractJson(string response)
    {
        var jsonStart = response.IndexOf('{');
        var jsonEnd = response.LastIndexOf('}');

        if (jsonStart >= 0 && jsonEnd > jsonStart)
        {
            return response.Substring(jsonStart, jsonEnd - jsonStart + 1);
        }

        jsonStart = response.IndexOf('[');
        jsonEnd = response.LastIndexOf(']');

        if (jsonStart >= 0 && jsonEnd > jsonStart)
        {
            return response.Substring(jsonStart, jsonEnd - jsonStart + 1);
        }

        return response;
    }
}

public class ClaudeRequest
{
    public required string Model { get; set; }
    public int MaxTokens { get; set; }
    public List<ClaudeMessage> Messages { get; set; } = new();
}

public class ClaudeMessage
{
    public required string Role { get; set; }
    public required string Content { get; set; }
}

public class ClaudeResponse
{
    public List<ClaudeContentBlock> Content { get; set; } = new();
    public string? StopReason { get; set; }
    public ClaudeUsage? Usage { get; set; }
}

public class ClaudeContentBlock
{
    public string Type { get; set; } = "text";
    public string Text { get; set; } = "";
}

public class ClaudeUsage
{
    public int InputTokens { get; set; }
    public int OutputTokens { get; set; }
}