namespace Event.Contracts.DTOs;

public class BookingRequestedMessage
{
    public int BookingId { get; set; }

    public int EventId { get; set; }

    public string UserId { get; set; } = string.Empty;

    public int Quantity { get; set; }

    public DateTime CreatedAt { get; set; }
}