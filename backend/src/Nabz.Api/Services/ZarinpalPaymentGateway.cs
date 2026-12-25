using System.Net.Http.Json;
using System.Text.Json;

namespace Nabz.Api.Services;

public sealed record PaymentStartResult(bool Success, string? Authority, string? PaymentUrl, string? Error);
public sealed record PaymentVerifyResult(bool Success, string? ReferenceId, string? Error, int Code);

public interface IPaymentGateway
{
    Task<PaymentStartResult> StartAsync(long orderId, decimal amountRial, string email, CancellationToken cancellationToken, string? callbackUrlOverride = null);
    Task<PaymentVerifyResult> VerifyAsync(string authority, decimal amountRial, CancellationToken cancellationToken);
}

public sealed class ZarinpalPaymentGateway(HttpClient http, IConfiguration configuration) : IPaymentGateway
{
    private string MerchantId => configuration["Payments:Zarinpal:MerchantId"] ?? "";
    private bool Sandbox => configuration.GetValue("Payments:Zarinpal:Sandbox", true);
    private string ApiBase => Sandbox ? "https://sandbox.zarinpal.com/pg/v4/payment" : "https://api.zarinpal.com/pg/v4/payment";

    public async Task<PaymentStartResult> StartAsync(long orderId, decimal amountRial, string email, CancellationToken cancellationToken, string? callbackUrlOverride = null)
    {
        if (string.IsNullOrWhiteSpace(MerchantId)) return new(false, null, null, "درگاه زرین‌پال پیکربندی نشده است.");
        if (amountRial < 1000 || amountRial > 1_000_000_000_000m || decimal.Truncate(amountRial) != amountRial)
            return new(false, null, null, "مبلغ سفارش برای درگاه معتبر نیست.");
        var callback = callbackUrlOverride ?? configuration["Payments:Zarinpal:CallbackUrl"];
        if (!Uri.TryCreate(callback, UriKind.Absolute, out var callbackUri) || callbackUri.Scheme != Uri.UriSchemeHttps && !Sandbox)
            return new(false, null, null, "آدرس بازگشت امن درگاه تنظیم نشده است.");
        var builder = new UriBuilder(callbackUri);
        builder.Query = string.IsNullOrWhiteSpace(builder.Query) ? $"orderId={orderId}" : $"{builder.Query.TrimStart('?')}&orderId={orderId}";
        var payload = new { merchant_id = MerchantId, amount = (long)amountRial, currency = "IRR", callback_url = builder.Uri.ToString(), description = $"پرداخت Ashkan Nabz - سفارش {orderId}", metadata = new { email, order_id = orderId.ToString() } };
        try
        {
            using var response = await http.PostAsJsonAsync($"{ApiBase}/request.json", payload, cancellationToken);
            using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync(cancellationToken));
            var data = json.RootElement.TryGetProperty("data", out var d) ? d : default;
            var code = data.ValueKind == JsonValueKind.Object && data.TryGetProperty("code", out var c) ? c.GetInt32() : -1;
            var authority = data.ValueKind == JsonValueKind.Object && data.TryGetProperty("authority", out var a) ? a.GetString() : null;
            if (!response.IsSuccessStatusCode || code != 100 || string.IsNullOrWhiteSpace(authority))
                return new(false, null, null, "ایجاد درخواست پرداخت در زرین‌پال ناموفق بود.");
            var host = Sandbox ? "https://sandbox.zarinpal.com/pg/StartPay/" : "https://www.zarinpal.com/pg/StartPay/";
            return new(true, authority, host + Uri.EscapeDataString(authority), null);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or JsonException)
        { return new(false, null, null, "ارتباط با درگاه پرداخت برقرار نشد."); }
    }

    public async Task<PaymentVerifyResult> VerifyAsync(string authority, decimal amountRial, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(MerchantId)) return new(false, null, "درگاه زرین‌پال پیکربندی نشده است.", -1);
        try
        {
            using var response = await http.PostAsJsonAsync($"{ApiBase}/verify.json", new { merchant_id = MerchantId, amount = (long)amountRial, authority }, cancellationToken);
            using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync(cancellationToken));
            var data = json.RootElement.TryGetProperty("data", out var d) ? d : default;
            var code = data.ValueKind == JsonValueKind.Object && data.TryGetProperty("code", out var c) ? c.GetInt32() : -1;
            var refId = data.ValueKind == JsonValueKind.Object && data.TryGetProperty("ref_id", out var r) ? r.ToString() : null;
            return new(response.IsSuccessStatusCode && code is 100 or 101, refId, code is 100 or 101 ? null : "تأیید پرداخت توسط درگاه انجام نشد.", code);
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException or JsonException)
        { return new(false, null, "ارتباط با درگاه برای تأیید پرداخت برقرار نشد.", -1); }
    }
}
