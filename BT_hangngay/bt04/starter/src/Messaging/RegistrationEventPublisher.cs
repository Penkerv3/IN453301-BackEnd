using System.Text.Json;
using Confluent.Kafka;

namespace EduHub.MiniApi.Messaging;

/// <summary>Event published after a registration has been saved (topic registration-created).</summary>
public record RegistrationCreated(
    int RegistrationId, int MemberId, string MemberEmail, int CourseId, string CourseTitle, DateTimeOffset OccurredAt);

public interface IRegistrationEventPublisher
{
    Task PublishAsync(RegistrationCreated evt, CancellationToken ct = default);
}

/// <summary>Kafka producer wrapper; register it as a singleton (one producer per process).</summary>
public sealed class KafkaRegistrationEventPublisher : IRegistrationEventPublisher, IDisposable
{
    private readonly IProducer<string, string> _producer;
    private readonly string _topic;
    private readonly ILogger<KafkaRegistrationEventPublisher> _log;

    public KafkaRegistrationEventPublisher(IConfiguration config, ILogger<KafkaRegistrationEventPublisher> log)
    {
        _log = log;
        _topic = config["Kafka:Topic"] ?? "registration-created";
        // TODO(bt04-3.2): build an IProducer<string, string> from a ProducerConfig:
        //   BootstrapServers = config["Kafka:BootstrapServers"], Acks = Acks.All,
        //   MessageTimeoutMs = 5000 (fail after 5 s instead of hanging when Kafka is down).
        var cfg = new ProducerConfig
        {
            BootstrapServers = config["Kafka:BootstrapServers"] ?? "localhost:9092",
            Acks = Acks.All,
            EnableIdempotence = true,
            MessageTimeoutMs = 5000,
        };
        _producer = new ProducerBuilder<string, string>(cfg).Build();
    }

    public async Task PublishAsync(RegistrationCreated evt, CancellationToken ct = default)
    {
        // TODO(bt04-3.2): ProduceAsync(_topic, new Message<string, string> { Key = ..., Value = json }, ct)
        //   Key: evt.MemberId.ToString() (same member -> same partition -> order kept).
        //   Value: JsonSerializer.Serialize(evt, JsonSerializerOptions.Web).
        var message = new Message<string, string>
        {
            Key = evt.MemberId.ToString(),
            Value = JsonSerializer.Serialize(evt, JsonSerializerOptions.Web),
        };
        var result = await _producer.ProduceAsync(_topic, message, ct);
        _log.LogInformation(
            "Published registration {RegistrationId} to {TopicPartitionOffset}",
            evt.RegistrationId,
            result.TopicPartitionOffset
        );
    }

    public void Dispose()
    {
        // TODO(bt04-3.2): Flush the producer (deliver buffered messages), then Dispose it.
        _producer.Flush(TimeSpan.FromSeconds(5));
        _producer.Dispose();
    }
}
