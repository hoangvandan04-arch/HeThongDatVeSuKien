namespace Event.Contracts.DTOs;

public class CreateBookingRequest
{
    public int EventId { get; set; }

    public string UserId { get; set; } = string.Empty;

    public int Quantity { get; set; }
}