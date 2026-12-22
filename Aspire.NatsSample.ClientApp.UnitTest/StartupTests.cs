using System.Net.Http.Json;
using System.Text;

using Microsoft.Extensions.DependencyInjection;

using NATS.Client.Core;

using NSubstitute;

namespace Aspire.NatsSample.ClientApp.UnitTest;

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

		Assert.Contains("\"/Publish\"", await client.GetStringAsync("/swagger/v1/swagger.json"));
	}

	[Fact]
	public async Task Publish_UsesTheRegisteredConnection()
	{
		await using var factory = CreateFactory();
		using var client = factory.CreateClient();

		using var response = await client.PostAsJsonAsync("/publish", "hello");

		response.EnsureSuccessStatusCode();
		await _connection.Received(1).PublishAsync(
			"aspire.nats.sample.publish",
			Arg.Is<byte[]>(b => Encoding.UTF8.GetString(b) == "hello"),
			Arg.Any<NatsHeaders?>(),
			Arg.Any<string?>(),
			Arg.Any<INatsSerialize<byte[]>?>(),
			Arg.Any<NatsPubOpts?>(),
			Arg.Any<CancellationToken>());
	}

	private IsolatedAppFactory CreateFactory() => new(services => services.AddSingleton(_connection));
}
