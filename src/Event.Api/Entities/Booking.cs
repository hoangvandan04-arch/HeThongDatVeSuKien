namespace Event.Api.Entities;

public class Booking
{
    public int Id { get; set; }

    public string UserId { get; set; } = string.Empty;

    public int EventId { get; set; }

    public Event? Event { get; set; }

    public int Quantity { get; set; }

    public string Status { get; set; } = "Pending";

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}