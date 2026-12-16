using System.Text.Json;
using Confluent.Kafka;
using Npgsql;

namespace EduHub.EmailWorker;

/// <summary>
/// Consumes registration-created and "sends" the confirmation email (here: writes a log line).
/// Delivery is at-least-once: the offset is committed only after the work is done, so a crash
/// can deliver the same event again. The email_log primary key makes the handler idempotent.
/// </summary>
public sealed class EmailWorker(IConfiguration config, NpgsqlDataSource db, ILogger<EmailWorker> log)
    : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        // Consume() blocks the thread; leave the host startup path first.
        await Task.Yield();

        var topic = config["Kafka:Topic"] ?? "registration-created";
        var cfg = new ConsumerConfig
        {
            BootstrapServers = config["Kafka:BootstrapServers"] ?? "localhost:9092",
            GroupId = config["Kafka:GroupId"] ?? "email-service",
            EnableAutoCommit = false,                     // commit by hand, after processing
            AutoOffsetReset = AutoOffsetReset.Earliest,   // a new group starts from the first event
        };

        using var consumer = new ConsumerBuilder<string, string>(cfg).Build();
        consumer.Subscribe(topic);
        log.LogInformation("Worker started: group {GroupId}, topic {Topic}", cfg.GroupId, topic);

        try
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                ConsumeResult<string, string> result;
                try
                {
                    result = consumer.Consume(stoppingToken);
                }
                catch (ConsumeException ex)
                {
                    // e.g. topic not created yet; wait and try again instead of crashing.
                    log.LogWarning("Consume error: {Reason}", ex.Error.Reason);
                    await Task.Delay(TimeSpan.FromSeconds(2), stoppingToken);
                    continue;
                }

                var evt = JsonSerializer.Deserialize<RegistrationCreated>(result.Message.Value, JsonSerializerOptions.Web);
                if (evt is null)
                {
                    log.LogWarning("Skipping unreadable message at {Offset}", result.TopicPartitionOffset);
                    consumer.Commit(result);
                    continue;
                }

                await HandleAsync(evt, result.TopicPartitionOffset, stoppingToken);

                // Only now remember the position: if the worker died above, the event comes back.
                consumer.Commit(result);
            }
        }
        catch (OperationCanceledException)
        {
            // Normal shutdown (docker stop / Ctrl+C).
        }
        finally
        {
            consumer.Close();   // leave the group cleanly so partitions are reassigned at once
        }
    }

    private async Task HandleAsync(RegistrationCreated evt, TopicPartitionOffset at, CancellationToken ct)
    {
        await using var conn = await db.OpenConnectionAsync(ct);
        await using var tx = await conn.BeginTransactionAsync(ct);

        // Claim the event: 1 row inserted = first time; 0 rows = already handled before.
        await using var claim = new NpgsqlCommand(
            "INSERT INTO email_log (registration_id) VALUES (@id) ON CONFLICT (registration_id) DO NOTHING",
            conn, tx);
        claim.Parameters.AddWithValue("id", evt.RegistrationId);
        if (await claim.ExecuteNonQueryAsync(ct) == 0)
        {
            log.LogInformation("Bỏ qua sự kiện trùng: registrationId={RegistrationId} đã gửi email ({Offset})",
                evt.RegistrationId, at);
            return;
        }

        // A real worker calls an SMTP / email API here; if it throws, the transaction rolls back,
        // the offset is not committed and the event is processed again.
        log.LogInformation(
            "Gửi email xác nhận: registrationId={RegistrationId} tới {Email}, khoá \"{CourseTitle}\" ({Offset})",
            evt.RegistrationId, evt.MemberEmail, evt.CourseTitle, at);

        await tx.CommitAsync(ct);
    }
}
