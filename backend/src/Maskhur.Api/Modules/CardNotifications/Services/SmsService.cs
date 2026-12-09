using System.Net.Http.Headers;
using System.Text;
using Maskhur.Api.Common;
using Maskhur.Api.Config;
using Microsoft.Extensions.Options;

namespace Maskhur.Api.Modules.CardNotifications.Services;

/// <summary>
/// Sends SMS through the Twilio REST API (plain HttpClient, no extra NuGet package).
/// Credentials come from configuration (user-secrets / environment variables), never from code.
/// </summary>
public class SmsService
{
    private readonly ILogger<SmsService> _logger;
    private readonly IHostEnvironment _env;
    private readonly IHttpClientFactory _http;
    private readonly TwilioSettings _twilio;

    public SmsService(ILogger<SmsService> logger, IHostEnvironment env,
        IHttpClientFactory http, IOptions<TwilioSettings> twilio)
    {
        _logger = logger;
        _env = env;
        _http = http;
        _twilio = twilio.Value;
    }

    public async Task SendAsync(string phoneNumber, string message, CancellationToken ct)
    {
        if (!_twilio.IsConfigured)
        {
            if (_env.IsDevelopment())
            {
                // Dev fallback so you can test without Twilio: the OTP shows in the console.
                _logger.LogWarning("[DEV SMS - Twilio not configured] to {Phone}: {Message}", phoneNumber, message);
                return;
            }
            throw new AppException("SMS provider is not configured.", 503, "sms_not_configured");
        }

        var form = new List<KeyValuePair<string, string>>
        {
            new("To", phoneNumber),
            new("Body", message)
        };
        if (!string.IsNullOrWhiteSpace(_twilio.MessagingServiceSid))
            form.Add(new("MessagingServiceSid", _twilio.MessagingServiceSid));
        else
            form.Add(new("From", _twilio.FromNumber));

        var url = $"https://api.twilio.com/2010-04-01/Accounts/{_twilio.AccountSid}/Messages.json";
        using var request = new HttpRequestMessage(HttpMethod.Post, url) { Content = new FormUrlEncodedContent(form) };
        var basic = Convert.ToBase64String(Encoding.ASCII.GetBytes($"{_twilio.AccountSid}:{_twilio.AuthToken}"));
        request.Headers.Authorization = new AuthenticationHeaderValue("Basic", basic);

        var client = _http.CreateClient();
        client.Timeout = TimeSpan.FromSeconds(15);

        HttpResponseMessage response;
        try
        {
            response = await client.SendAsync(request, ct);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            _logger.LogError(ex, "Twilio request failed for {Phone}", phoneNumber);
            throw new AppException("Could not send the SMS. Please try again.", 502, "sms_failed");
        }

        using (response)
        {
            if (response.IsSuccessStatusCode)
            {
                _logger.LogInformation("SMS sent to {Phone}", phoneNumber);   // never log the message body (it holds the OTP)
                return;
            }

            // Twilio error body: {"code":21608,"message":"...","status":400}
            var body = await response.Content.ReadAsStringAsync(ct);
            _logger.LogError("Twilio rejected SMS to {Phone}: HTTP {Status} {Body}", phoneNumber, (int)response.StatusCode, body);
            throw new AppException("Could not send the SMS. Please try again.", 502, "sms_failed");
        }
    }
}
