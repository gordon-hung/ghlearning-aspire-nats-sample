using System.Text;
using System.Text.Json;

using Aspire.NatsSample.ClientApp.Controllers;

using NATS.Client.Core;

using NSubstitute;

namespace Aspire.NatsSample.ClientApp.UnitTest.Controllers;

public class RequestControllerTests
{
	[Fact]
	public async Task RequestAsync_SendsRequestAndDeserializesReply()
	{
		var token = Guid.NewGuid();
		var logAt = new DateTimeOffset(2024, 1, 1, 0, 0, 0, TimeSpan.Zero);
		var replyJson = JsonSerializer.SerializeToUtf8Bytes(new
		{
			LogAt = logAt,
			RequestSubject = "aspire.nats.sample.reply",
			RequestMessage = "ping",
			ReceiveSubject = "aspire.nats.sample.reply",
			ReceiveGroup = "",
			ReceiveToken = token
		});

		var connection = Substitute.For<INatsConnection>();
		connection.RequestAsync(
				"aspire.nats.sample.reply",
				Arg.Any<ReadOnlyMemory<byte>>(),
				Arg.Any<NatsHeaders?>(),
				Arg.Any<INatsSerialize<ReadOnlyMemory<byte>>?>(),
				Arg.Any<INatsDeserialize<ReadOnlyMemory<byte>>?>(),
				Arg.Any<NatsPubOpts?>(),
				Arg.Any<NatsSubOpts?>(),
				Arg.Any<CancellationToken>())
			.Returns(new NatsMsg<ReadOnlyMemory<byte>>("_INBOX.reply", null, replyJson.Length, null, replyJson, connection));

		var actual = await new RequestController(connection).RequestAsync("ping");

		Assert.NotNull(actual);
		Assert.Equal("ping", actual.RequestMessage);
		Assert.Equal("aspire.nats.sample.reply", actual.ReceiveSubject);
		Assert.Equal(token, actual.ReceiveToken);
		Assert.Equal(logAt, actual.LogAt);
		await connection.Received(1).RequestAsync(
			"aspire.nats.sample.reply",
			Arg.Is<ReadOnlyMemory<byte>>(d => Encoding.UTF8.GetString(d.ToArray()) == "ping"),
			Arg.Any<NatsHeaders?>(),
			Arg.Any<INatsSerialize<ReadOnlyMemory<byte>>?>(),
			Arg.Any<INatsDeserialize<ReadOnlyMemory<byte>>?>(),
			Arg.Any<NatsPubOpts?>(),
			Arg.Any<NatsSubOpts?>(),
			Arg.Any<CancellationToken>());
	}
}
