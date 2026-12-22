using Microsoft.Extensions.DependencyInjection;

using NATS.Client.Core;

using NSubstitute;

namespace Aspire.NatsSample.ServiceApp.UnitTest;

public class StartupTests
{
	private readonly INatsConnection _connection = Substitute.For<INatsConnection>();

	[Fact]
	public async Task Alive_ReturnsHealthy()
	{
		await using var factory = CreateFactory();
		using var client = factory.CreateClient();

		Assert.Equal("Healthy", await client.GetStringAsync("/alive"));
	}

	[Fact]
	public async Task Swagger_DescribesTheEndpoints()
	{
		await using var factory = CreateFactory();
		using var client = factory.CreateClient();

		Assert.Contains("\"/Info\"", await client.GetStringAsync("/swagger/v1/swagger.json"));
	}

	[Fact]
	public async Task Startup_SubscribesToEverySubject()
	{
		(string Subject, string? Group)[] expected =
		[
			("aspire.nats.sample.*", null),
			("aspire.nats.sample.group", "aspire.nats.sample.publish.group.a"),
			("aspire.nats.sample.group", "aspire.nats.sample.publish.group.b"),
			("aspire.nats.sample.publish", null),
			("aspire.nats.sample.reply", null),
		];
		await using var factory = CreateFactory();
		using var client = factory.CreateClient();

		var deadline = DateTime.UtcNow.AddSeconds(10);
		while (GetSubscriptions().Length < expected.Length && DateTime.UtcNow < deadline)
		{
			await Task.Delay(20);
		}

		Assert.Equal(expected, GetSubscriptions());
	}

	private (string Subject, string? Group)[] GetSubscriptions()
		=> [.. _connection.ReceivedCalls()
			.Where(x => x.GetMethodInfo().Name == nameof(INatsConnection.SubscribeAsync))
			.Select(x => x.GetArguments())
			.Select(x => ((string)x[0]!, (string?)x[1]))
			.OrderBy(x => x.Item1, StringComparer.Ordinal)
			.ThenBy(x => x.Item2, StringComparer.Ordinal)];

	private IsolatedAppFactory CreateFactory() => new(services => services.AddSingleton(_connection));
}
