using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using GameStop.Models;

namespace GameStop.Services;

public class AzureFunctionNotifier : IFunctionNotifier
{
    private readonly HttpClient _httpClient;
    private readonly IConfiguration _configuration;
    private readonly ILogger<AzureFunctionNotifier> _logger;

    public AzureFunctionNotifier(HttpClient httpClient, IConfiguration configuration, ILogger<AzureFunctionNotifier> logger)
    {
        _httpClient = httpClient;
        _configuration = configuration;
        _logger = logger;
    }

    public async Task NotifyProcessedAsync(ProcessingStatusRecord record, CancellationToken cancellationToken = default)
    {
        var baseUrl = _configuration["AzureFunction:BaseUrl"];
        var path = _configuration["AzureFunction:ProcessEndpointPath"] ?? "/api/process-event";
        var key = _configuration["AzureFunction:FunctionKey"];

        if (string.IsNullOrWhiteSpace(baseUrl))
        {
            _logger.LogWarning("Azure Function base URL is not configured. Skipping function notification.");
            return;
        }

        var requestUri = $"{baseUrl.TrimEnd('/')}{path}";
        if (!string.IsNullOrWhiteSpace(key))
        {
            requestUri = $"{requestUri}?code={Uri.EscapeDataString(key)}";
        }

        var json = JsonSerializer.Serialize(record);
        using var request = new HttpRequestMessage(HttpMethod.Post, requestUri)
        {
            Content = new StringContent(json, Encoding.UTF8, "application/json")
        };
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));

        try
        {
            using var response = await _httpClient.SendAsync(request, cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                _logger.LogWarning("Function call failed with status code {StatusCode}", response.StatusCode);
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error while calling Azure Function notifier.");
        }
    }
}
