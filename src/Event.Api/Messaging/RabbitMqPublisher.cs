using System.Text;
using System.Text.Json;
using Event.Contracts.DTOs;
using RabbitMQ.Client;

namespace Event.Api.Messaging;

public class RabbitMqPublisher
{
    private readonly string _queueName = "booking-requests";

    public async Task PublishAsync(BookingRequestedMessage message)
    {
        var factory = new ConnectionFactory
        {
            HostName = "localhost",
            UserName = "guest",
            Password = "guest"
        };

        await using var connection = await factory.CreateConnectionAsync();
        await using var channel = await connection.CreateChannelAsync();

        await channel.QueueDeclareAsync(
            queue: _queueName,
            durable: true,
            exclusive: false,
            autoDelete: false,
            arguments: null
        );

        var json = JsonSerializer.Serialize(message);
        var body = Encoding.UTF8.GetBytes(json);

        var properties = new BasicProperties
        {
            Persistent = true
        };

        await channel.BasicPublishAsync(
            exchange: "",
            routingKey: _queueName,
            mandatory: true,
            basicProperties: properties,
            body: body
        );
    }
}
