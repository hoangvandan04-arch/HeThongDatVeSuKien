namespace Event.Api.Entities;

public class Event
{
    public int Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public string Description { get; set; } = string.Empty;

    public DateTime EventDate { get; set; }

    public decimal Price { get; set; }

    public int TotalTickets { get; set; }

    public int AvailableTickets { get; set; }

    public ICollection<Booking> Bookings { get; set; } = new List<Booking>();
}