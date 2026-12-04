// Copyright 2026 Peaceful Studio OÜ
// SPDX-License-Identifier: Apache-2.0

using AwesomeAssertions;
using Canton.Ledger.Abstractions;
using System.Net;
using System.Net.Http;
using System.Text;
using Canton.Ledger.Rest.Client;
using Daml.Ledger.Abstractions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Http;
using Xunit;

namespace MiniDemo.Tests;

public class LedgerTokenProviderTests
{
    [Fact]
    public async Task GetTokenAsync_asks_the_source_on_every_call_so_a_refreshed_token_reaches_the_clients()
    {
        var issued = 0;
        var provider = new LedgerTokenProvider(_ => Task.FromResult($"token-{++issued}"));

        var first = await provider.GetTokenAsync(TestContext.Current.CancellationToken);
        var second = await provider.GetTokenAsync(TestContext.Current.CancellationToken);

        first.Should().Be("token-1");
        second.Should().Be("token-2");
    }

    [Fact]
    public async Task GetTokenAsync_hands_the_caller_cancellation_token_to_the_source()
    {
        using var cancellation = new CancellationTokenSource();
        CancellationToken seen = default;
        var provider = new LedgerTokenProvider(token =>
        {
            seen = token;
            return Task.FromResult("token");
        });

        await provider.GetTokenAsync(cancellation.Token);

        seen.Should().Be(cancellation.Token);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task RestClient_sends_a_refreshed_token_on_each_call_whatever_the_registration_order(bool providerFirst)
    {
        var issued = 0;
        var provider = new LedgerTokenProvider(_ => Task.FromResult($"token-{++issued}"));
        var handler = new RecordingHandler();
        var services = new ServiceCollection();
        if (providerFirst)
            services.AddSingleton<ITokenProvider>(provider);
        services.AddRestLedgerClient(options =>
        {
            options.HttpAddress = "http://localhost:11975";
            options.UserId = "user";
        });
        if (!providerFirst)
            services.AddSingleton<ITokenProvider>(provider);
        services.ConfigureAll<HttpClientFactoryOptions>(options =>
            options.HttpMessageHandlerBuilderActions.Add(builder => builder.PrimaryHandler = handler));
        await using var container = services.BuildServiceProvider();
        var client = container.GetRequiredService<ICantonLedgerClient>();

        await client.GetLedgerEndAsync(cancellationToken: TestContext.Current.CancellationToken);
        await client.GetLedgerEndAsync(cancellationToken: TestContext.Current.CancellationToken);

        handler.Authorizations.Should().Equal("Bearer token-1", "Bearer token-2");
    }

    private sealed class RecordingHandler : HttpMessageHandler
    {
        public List<string?> Authorizations { get; } = [];

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Authorizations.Add(request.Headers.Authorization?.ToString());
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent("""{"offset":7}""", Encoding.UTF8, "application/json"),
            });
        }
    }
}
