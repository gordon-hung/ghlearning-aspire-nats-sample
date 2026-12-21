using System.Text;

using Aspire.NatsSample.ClientApp.Controllers;

using NATS.Client.Core;

using NSubstitute;

namespace Aspire.NatsSample.ClientApp.UnitTest.Controllers;

public class PublishControllerTests
{
	[Fact]
	public async Task PublishAsync_PublishesUtf8MessageToPublishSubject()
	{
		var connection = Substitute.For<INatsConnection>();

		await new PublishController(connection).PublishAsync("hello");

		await connection.Received(1).PublishAsync(
			"aspire.nats.sample.publish",
			Arg.Is<byte[]>(b => Encoding.UTF8.GetString(b) == "hello"),
			Arg.Any<NatsHeaders?>(),
			Arg.Any<string?>(),
			Arg.Any<INatsSerialize<byte[]>?>(),
			Arg.Any<NatsPubOpts?>(),
			Arg.Any<CancellationToken>());
	}

	[Fact]
	public async Task GroupPublishAsync_PublishesUtf8MessageToGroupSubject()
	{
		var connection = Substitute.For<INatsConnection>();

		await new GroupController(connection).PublishAsync("to-group");

		await connection.Received(1).PublishAsync(
			"aspire.nats.sample.group",
			Arg.Is<byte[]>(b => Encoding.UTF8.GetString(b) == "to-group"),
			Arg.Any<NatsHeaders?>(),
			Arg.Any<string?>(),
			Arg.Any<INatsSerialize<byte[]>?>(),
			Arg.Any<NatsPubOpts?>(),
			Arg.Any<CancellationToken>());
	}
}
