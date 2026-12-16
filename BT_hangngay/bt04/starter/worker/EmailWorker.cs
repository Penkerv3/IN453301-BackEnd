using System.Text.Json;
using Confluent.Kafka;
using Npgsql;

namespace EduHub.EmailWorker;

/// <summary>
/// Consumes registration-created and "sends" the confirmation email (writes a log line).
/// Delivery is at-least-once, so the handler must be idempotent.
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
            // TODO(bt04-3.3): EnableAutoCommit = false, AutoOffsetReset = AutoOffsetReset.Earliest
            EnableAutoCommit = false,
            AutoOffsetReset = AutoOffsetReset.Earliest,
        };
        log.LogInformation("Worker skeleton started: group {GroupId}", cfg.GroupId);

        // TODO(bt04-3.3):
        //   1. Build an IConsumer<string, string>, Subscribe(config["Kafka:Topic"]).
        //   2. Loop until stoppingToken is cancelled: var r = consumer.Consume(stoppingToken);
        //      deserialize r.Message.Value into RegistrationCreated (JsonSerializerOptions.Web),
        //      await HandleAsync(evt, ...), then consumer.Commit(r)  (commit AFTER processing).
        //   3. Catch OperationCanceledException (normal shutdown); finally consumer.Close().
        using var consumer = new ConsumerBuilder<string, string>(cfg).Build();
        consumer.Subscribe(topic);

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

                consumer.Commit(result);
            }
        }
        catch (OperationCanceledException)
        {
            // Normal shutdown.
        }
        finally
        {
            consumer.Close();
        }
    }

    // TODO(bt04-3.3): make this idempotent: if evt.RegistrationId was already handled, log
    //   "Bỏ qua sự kiện trùng: registrationId=..." and return. Remember handled ids in PostgreSQL
    //   (table email_log, INSERT ... ON CONFLICT DO NOTHING) or, at least, in a HashSet<int>.
    private async Task HandleAsync(RegistrationCreated evt, TopicPartitionOffset at, CancellationToken ct)
    {
        await using var conn = await Database.OpenConnectionAsync(ct);
        await using var tx = await conn.BeginTransactionAsync(ct);

        await using var claim = new NpgsqlCommand(
            "INSERT INTO email_log (registration_id) VALUES (@id) ON CONFLICT (registration_id) DO NOTHING",
            conn,
            tx
        );
        claim.Parameters.AddWithValue("id", evt.RegistrationId);
        if (await claim.ExecuteNonQueryAsync(ct) == 0)
        {
            log.LogInformation(
                "Bỏ qua sự kiện trùng: registrationId={RegistrationId} đã gửi email ({Offset})",
                evt.RegistrationId,
                at
            );
            return;
        }

        log.LogInformation(
            "Gửi email xác nhận: registrationId={RegistrationId} tới {Email}, khoá \"{CourseTitle}\" ({Offset})",
            evt.RegistrationId,
            evt.MemberEmail,
            evt.CourseTitle,
            at
        );

        await tx.CommitAsync(ct);
    }

    // Use this data source in HandleAsync for the email_log table (it also keeps the constructor
    // parameter "read", so the skeleton builds without warning CS9113).
    private NpgsqlDataSource Database => db;
}
