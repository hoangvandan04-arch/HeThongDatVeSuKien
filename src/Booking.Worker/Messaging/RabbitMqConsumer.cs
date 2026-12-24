using System.Text;
using System.Text.Json;
using Booking.Worker.Messaging;
using Event.Api.Data;
using Event.Contracts.DTOs;
using Microsoft.EntityFrameworkCore;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace Booking.Worker.Messaging;

public class RabbitMqConsumer : BackgroundService
{
    private readonly ILogger<RabbitMqConsumer> _logger;
    private readonly IServiceScopeFactory _scopeFactory;
    private const string QueueName = "booking-requests";

    public RabbitMqConsumer(
        ILogger<RabbitMqConsumer> logger,
        IServiceScopeFactory scopeFactory)
    {
        _logger = logger;
        _scopeFactory = scopeFactory;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var factory = new ConnectionFactory
        {
            HostName = "localhost",
            UserName = "guest",
            Password = "guest"
        };

        await using var connection =
            await factory.CreateConnectionAsync(stoppingToken);

        await using var channel =
            await connection.CreateChannelAsync(
                cancellationToken: stoppingToken);

        await channel.QueueDeclareAsync(
            queue: QueueName,
            durable: true,
            exclusive: false,
            autoDelete: false,
            arguments: null,
            cancellationToken: stoppingToken);

        var consumer = new AsyncEventingBasicConsumer(channel);

        consumer.ReceivedAsync += async (_, ea) =>
        {
            try
            {
                var json = Encoding.UTF8.GetString(ea.Body.ToArray());

                var message =
                    JsonSerializer.Deserialize<BookingRequestedMessage>(json);

                if (message == null)
                    throw new InvalidOperationException(
                        "Thong diep dat ve khong hop le.");

                using var scope = _scopeFactory.CreateScope();
                var db = scope.ServiceProvider
                    .GetRequiredService<AppDbContext>();

                await using var transaction =
                    await db.Database.BeginTransactionAsync(stoppingToken);

                var booking = await db.Bookings
                    .FirstOrDefaultAsync(
                        b => b.Id == message.BookingId,
                        stoppingToken);

                if (booking == null)
                {
                    _logger.LogWarning(
                        "Khong tim thay booking {BookingId}.",
                        message.BookingId);

                    await transaction.RollbackAsync(stoppingToken);
                    await channel.BasicAckAsync(
                        ea.DeliveryTag, false, stoppingToken);
                    return;
                }

                // Kiem tra thong diep co khop voi booking trong database
                if (booking.EventId != message.EventId ||
                    booking.Quantity != message.Quantity ||
                    booking.Quantity <= 0)
                {
                    throw new InvalidOperationException(
                        "Thong tin booking khong khop voi database.");
                }

                // Tranh xu ly lap lai booking da duoc xu ly
                if (booking.Status != "Pending")
                {
                    _logger.LogInformation(
                        "Booking {BookingId} da duoc xu ly: {Status}",
                        booking.Id, booking.Status);

                    await transaction.CommitAsync(stoppingToken);
                    await channel.BasicAckAsync(
                        ea.DeliveryTag, false, stoppingToken);
                    return;
                }

                // Tru so ve neu su kien con du ve
                var affectedRows =
                    await db.Database.ExecuteSqlInterpolatedAsync(
                        $@"UPDATE Events
                           SET AvailableTickets = AvailableTickets - {message.Quantity}
                           WHERE Id = {message.EventId}
                             AND AvailableTickets >= {message.Quantity}",
                        stoppingToken);

                if (affectedRows == 1)
                {
                    booking.Status = "Confirmed";

                    _logger.LogInformation(
                        "Booking {BookingId} da duoc xac nhan.",
                        booking.Id);
                }
                else
                {
                    booking.Status = "Rejected";

                    _logger.LogWarning(
                        "Booking {BookingId} bi tu choi do khong du ve.",
                        booking.Id);
                }

                await db.SaveChangesAsync(stoppingToken);
                await transaction.CommitAsync(stoppingToken);

                await channel.BasicAckAsync(
                    ea.DeliveryTag, false, stoppingToken);
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex, "Loi khi xu ly thong diep dat ve.");

                await channel.BasicNackAsync(
                    ea.DeliveryTag,
                    multiple: false,
                    requeue: false,
                    cancellationToken: stoppingToken);
            }
        };

        await channel.BasicConsumeAsync(
            queue: QueueName,
            autoAck: false,
            consumer: consumer,
            cancellationToken: stoppingToken);

        _logger.LogInformation(
            "Booking Worker dang lang nghe RabbitMQ queue: {QueueName}",
            QueueName);

        await Task.Delay(Timeout.Infinite, stoppingToken);
    }
}
