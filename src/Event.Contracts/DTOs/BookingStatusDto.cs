namespace Event.Contracts.DTOs;

public class BookingStatusDto
{
    public int BookingId { get; set; }

    public string Status { get; set; } = "Pending";

    public string Message { get; set; } = string.Empty;
}