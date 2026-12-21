using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Json;

using Aspire.NatsSample.ServiceApp.Services;

using Microsoft.Extensions.Hosting;

using NATS.Client.Core;

using NSubstitute;

namespace Aspire.NatsSample.ServiceApp.UnitTest.Services;

public class NatsSubscriberServicesTests
{
	public static TheoryData<string, string> Subscriptions => new()
	{
		{ "aspire.nats.sample.publish", "" },
		{ "aspire.nats.sample.group", "aspire.nats.sample.publish.group.a" },
		{ "aspire.nats.sample.*", "" },
	};

	[Theory]
	[MemberData(nameof(Subscriptions))]
	public async Task NatsBackgroundService_LogsEveryReceivedMessage(string subject, string group)
	{
		var logger = new TestLogger<NatsBackgroundService>();
		var connection = CreateConnection(subject, group, "one", "two");

		await RunAsync(new NatsBackgroundService(logger, connection, subject, group));

		Assert.Equal(2, logger.Messages.Count);
		AssertLog(logger.Messages[0], "one", subject, group);
		AssertLog(logger.Messages[1], "two", subject, group);
	}

	[Fact]
	public async Task NatsGroupABackgroundService_SubscribesWithQueueGroup()
	{
		const string subject = "aspire.nats.sample.group";
		const string group = "aspire.nats.sample.publish.group.a";
		var logger = new TestLogger<NatsGroupABackgroundService>();
		var connection = CreateConnection(subject, group, "a");

		await RunAsync(new NatsGroupABackgroundService(logger, connection, subject, group));

		AssertLog(Assert.Single(logger.Messages), "a", subject, group);
	}

	[Fact]
	public async Task NatsGroupBBackgroundService_SubscribesWithQueueGroup()
	{
		const string subject = "aspire.nats.sample.group";
		const string group = "aspire.nats.sample.publish.group.b";
		var logger = new TestLogger<NatsGroupBBackgroundService>();
		var connection = CreateConnection(subject, group, "b");

		await RunAsync(new NatsGroupBBackgroundService(logger, connection, subject, group));

		AssertLog(Assert.Single(logger.Messages), "b", subject, group);
	}

	[Fact]
	public async Task NatsBroadcastBackgroundService_LogsWildcardMessages()
	{
		const string subject = "aspire.nats.sample.*";
		var logger = new TestLogger<NatsBroadcastBackgroundService>();
		var connection = CreateConnection(subject, "", "broadcast");

		await RunAsync(new NatsBroadcastBackgroundService(logger, connection, subject, string.Empty));

		AssertLog(Assert.Single(logger.Messages), "broadcast", subject, "");
	}

	[Fact]
	public async Task NatsReplyBackgroundService_RepliesWithReceivedData()
	{
		const string subject = "aspire.nats.sample.reply";
		var logger = new TestLogger<NatsReplyBackgroundService>();
		var connection = CreateConnection(subject, "", "ping");

		await RunAsync(new NatsReplyBackgroundService(logger, connection, subject, string.Empty));

		AssertLog(Assert.Single(logger.Messages), "ping", subject, "");
		var call = Assert.Single(connection.ReceivedCalls(), c => c.GetMethodInfo().Name == nameof(INatsConnection.PublishAsync));
		Assert.Equal("_INBOX.reply", call.GetArguments()[0]);
		using var reply = JsonDocument.Parse((byte[])call.GetArguments()[1]!);
		Assert.Equal("ping", reply.RootElement.GetProperty("RequestMessage").GetString());
		Assert.True(reply.RootElement.TryGetProperty("ReceiveToken", out _));
	}

	private static INatsConnection CreateConnection(string subject, string group, params string[] messages)
	{
		var connection = Substitute.For<INatsConnection>();
		connection.SubscribeAsync(
				subject,
				string.IsNullOrEmpty(group) ? null : group,
				Arg.Any<INatsDeserialize<ReadOnlyMemory<byte>>?>(),
				Arg.Any<NatsSubOpts?>(),
				Arg.Any<CancellationToken>())
			.Returns(_ => ToAsync(messages.Select(m =>
			{
				var data = Encoding.UTF8.GetBytes(m);
				return new NatsMsg<ReadOnlyMemory<byte>>(subject, "_INBOX.reply", data.Length, null, data, connection);
			})));
		return connection;
	}

	private static async IAsyncEnumerable<NatsMsg<ReadOnlyMemory<byte>>> ToAsync(
		IEnumerable<NatsMsg<ReadOnlyMemory<byte>>> items,
		[EnumeratorCancellation] CancellationToken cancellationToken = default)
	{
		foreach (var item in items)
		{
			cancellationToken.ThrowIfCancellationRequested();
			await Task.Yield();
			yield return item;
		}
	}

	private static async Task RunAsync(BackgroundService service)
	{
		await service.StartAsync(CancellationToken.None);
		await service.ExecuteTask!.WaitAsync(TimeSpan.FromSeconds(10));
		await service.StopAsync(CancellationToken.None);
	}

	private static void AssertLog(string message, string expectedMessage, string subject, string group)
	{
		using var json = JsonDocument.Parse(message);
		Assert.Equal(subject, json.RootElement.GetProperty("RequestSubject").GetString());
		Assert.Equal(expectedMessage, json.RootElement.GetProperty("RequestMessage").GetString());
		Assert.Equal(subject, json.RootElement.GetProperty("ReceiveSubject").GetString());
		Assert.Equal(group, json.RootElement.GetProperty("ReceiveGroup").GetString());
	}
}
