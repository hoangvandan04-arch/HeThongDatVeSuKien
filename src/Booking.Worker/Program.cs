using Booking.Worker.Messaging;
using Event.Api.Data;
using Microsoft.EntityFrameworkCore;

var builder = Host.CreateApplicationBuilder(args);

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(
        builder.Configuration.GetConnectionString("DefaultConnection")
    )
);

builder.Services.AddHostedService<RabbitMqConsumer>();

var host = builder.Build();

host.Run();
