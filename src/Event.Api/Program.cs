using Event.Api.Data;
using Event.Api.Entities;
using Event.Api.Messaging;
using Event.Contracts.DTOs;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(
        builder.Configuration.GetConnectionString("DefaultConnection")
    )
);

builder.Services.AddSingleton<RabbitMqPublisher>();

var app = builder.Build();

app.MapGet("/", () => "Event Booking API is running!");

app.MapGet("/api/events", async (AppDbContext db) =>
{
    var events = await db.Events
        .AsNoTracking()
        .Select(e => new EventDto
        {
            Id = e.Id,
            Name = e.Name,
            Description = e.Description,
            EventDate = e.EventDate,
            Price = e.Price,
            TotalTickets = e.TotalTickets,
            AvailableTickets = e.AvailableTickets
        })
        .ToListAsync();

    return Results.Ok(events);
});

app.MapGet("/api/events/{id:int}", async (int id, AppDbContext db) =>
{
    var e = await db.Events
        .AsNoTracking()
        .FirstOrDefaultAsync(x => x.Id == id);

    if (e == null)
        return Results.NotFound(new { Message = "Không tìm thấy sự kiện." });

    return Results.Ok(new EventDto
    {
        Id = e.Id,
        Name = e.Name,
        Description = e.Description,
        EventDate = e.EventDate,
        Price = e.Price,
        TotalTickets = e.TotalTickets,
        AvailableTickets = e.AvailableTickets
    });
});

app.MapPost("/api/bookings", async (
    CreateBookingRequest request,
    AppDbContext db,
    RabbitMqPublisher publisher) =>
{
    if (string.IsNullOrWhiteSpace(request.UserId))
        return Results.BadRequest(new { Message = "UserId không được để trống." });

    if (request.Quantity <= 0)
        return Results.BadRequest(new { Message = "Số lượng vé phải lớn hơn 0." });

    var eventExists = await db.Events
        .AnyAsync(e => e.Id == request.EventId);

    if (!eventExists)
        return Results.NotFound(new { Message = "Sự kiện không tồn tại." });

    var booking = new Booking
    {
        EventId = request.EventId,
        UserId = request.UserId.Trim(),
        Quantity = request.Quantity,
        Status = "Pending",
        CreatedAt = DateTime.UtcNow
    };

    db.Bookings.Add(booking);
    await db.SaveChangesAsync();

    var message = new BookingRequestedMessage
    {
        BookingId = booking.Id,
        EventId = booking.EventId,
        UserId = booking.UserId,
        Quantity = booking.Quantity,
        CreatedAt = booking.CreatedAt
    };

    try
    {
        await publisher.PublishAsync(message);
    }
    catch (Exception ex)
    {
        booking.Status = "QueueError";
        await db.SaveChangesAsync();

        return Results.Problem(
            title: "Không gửi được yêu cầu đến RabbitMQ",
            detail: ex.Message,
            statusCode: 503
        );
    }

    return Results.Created($"/api/bookings/{booking.Id}", new BookingDto
    {
        Id = booking.Id,
        UserId = booking.UserId,
        EventId = booking.EventId,
        Quantity = booking.Quantity,
        Status = booking.Status,
        CreatedAt = booking.CreatedAt
    });
});


app.MapGet("/api/bookings/{id:int}", async (int id, AppDbContext db) =>
{
    var booking = await db.Bookings
        .AsNoTracking()
        .FirstOrDefaultAsync(b => b.Id == id);

    if (booking == null)
    {
        return Results.NotFound(new
        {
            Message = "Khong tim thay don dat ve."
        });
    }

    var message = booking.Status switch
    {
        "Pending" => "Don dat ve dang cho xu ly.",
        "Confirmed" => "Dat ve thanh cong.",
        "Rejected" => "Dat ve that bai do khong du ve.",
        "QueueError" => "Khong gui duoc yeu cau den he thong xu ly.",
        _ => "Trang thai don dat ve: " + booking.Status
    };

    return Results.Ok(new BookingStatusDto
    {
        BookingId = booking.Id,
        Status = booking.Status,
        Message = message
    });
});

app.Run();

