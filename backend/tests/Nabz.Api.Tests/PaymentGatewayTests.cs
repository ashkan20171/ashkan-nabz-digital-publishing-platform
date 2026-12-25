using System.Net;
using Microsoft.Extensions.Configuration;
using Nabz.Api.Services;
using Xunit;

namespace Nabz.Api.Tests;

public sealed class PaymentGatewayTests
{
    [Fact]
    public async Task StartReturnsPaymentUrlWhenGatewayAcceptsRequest()
    {
        var configuration = Config(new Dictionary<string, string?>
        {
            ["Payments:Zarinpal:MerchantId"] = "11111111-2222-3333-4444-555555555555",
            ["Payments:Zarinpal:Sandbox"] = "true",
            ["Payments:Zarinpal:CallbackUrl"] = "https://example.test/api/payments/zarinpal/callback"
        });
        var handler = new StubHandler((_, _) => Task.FromResult(JsonResponse("""{"data":{"code":100,"authority":"A000000000000000000000000000000001"}}""")));
        var gateway = new ZarinpalPaymentGateway(new HttpClient(handler), configuration);

        var result = await gateway.StartAsync(42, 1490000m, "member@example.test", CancellationToken.None);

        Assert.True(result.Success);
        Assert.Equal("A000000000000000000000000000000001", result.Authority);
        Assert.Equal("https://sandbox.zarinpal.com/pg/StartPay/A000000000000000000000000000000001", result.PaymentUrl);
        Assert.Contains("orderId=42", handler.LastBody);
    }

    [Fact]
    public async Task StartPreservesWalletTopUpCallbackQuery()
    {
        var configuration = Config(new Dictionary<string, string?>
        {
            ["Payments:Zarinpal:MerchantId"] = "merchant",
            ["Payments:Zarinpal:Sandbox"] = "true",
            ["Payments:Zarinpal:CallbackUrl"] = "https://example.test/api/payments/zarinpal/callback"
        });
        var handler = new StubHandler((_, _) => Task.FromResult(JsonResponse("""{"data":{"code":100,"authority":"A000000000000000000000000000000002"}}""")));
        var gateway = new ZarinpalPaymentGateway(new HttpClient(handler), configuration);
        var result = await gateway.StartAsync(9, 50000m, "member@example.test", CancellationToken.None,
            "https://example.test/api/payments/zarinpal/wallet-callback?topupId=9");
        Assert.True(result.Success);
        Assert.Contains("topupId=9", handler.LastBody);
        Assert.Contains("orderId=9", handler.LastBody);
    }

    [Fact]
    public async Task StartRejectsInvalidAmountBeforeCallingProvider()
    {
        var configuration = Config(new Dictionary<string, string?>
        {
            ["Payments:Zarinpal:MerchantId"] = "merchant",
            ["Payments:Zarinpal:Sandbox"] = "true",
            ["Payments:Zarinpal:CallbackUrl"] = "https://example.test/callback"
        });
        var handler = new StubHandler((_, _) => throw new InvalidOperationException("Provider must not be called."));
        var gateway = new ZarinpalPaymentGateway(new HttpClient(handler), configuration);

        var result = await gateway.StartAsync(1, 0m, "member@example.test", CancellationToken.None);

        Assert.False(result.Success);
        Assert.Null(handler.LastRequest);
    }

    [Fact]
    public async Task VerifyAcceptsAlreadyVerifiedResponseForIdempotentCallback()
    {
        var configuration = Config(new Dictionary<string, string?>
        {
            ["Payments:Zarinpal:MerchantId"] = "merchant",
            ["Payments:Zarinpal:Sandbox"] = "true"
        });
        var handler = new StubHandler((_, _) => Task.FromResult(JsonResponse("""{"data":{"code":101,"ref_id":123456789}}""")));
        var gateway = new ZarinpalPaymentGateway(new HttpClient(handler), configuration);

        var result = await gateway.VerifyAsync("A000000000000000000000000000000001", 1490000m, CancellationToken.None);

        Assert.True(result.Success);
        Assert.Equal(101, result.Code);
        Assert.Equal("123456789", result.ReferenceId);
    }

    private static IConfiguration Config(Dictionary<string, string?> values) => new ConfigurationBuilder().AddInMemoryCollection(values).Build();
    private static HttpResponseMessage JsonResponse(string body) => new(HttpStatusCode.OK) { Content = new StringContent(body, System.Text.Encoding.UTF8, "application/json") };

    private sealed class StubHandler(Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> send) : HttpMessageHandler
    {
        public HttpRequestMessage? LastRequest { get; private set; }
        public string LastBody { get; private set; } = "";
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            LastRequest = request;
            LastBody = request.Content is null ? "" : await request.Content.ReadAsStringAsync(cancellationToken);
            return await send(request, cancellationToken);
        }
    }
}
