using FluentValidation;
using HospitalSystem.Application.Behaviours;
using HospitalSystem.Application.Commands;
using HospitalSystem.Domain.Interfaces;
using HospitalSystem.Infrastructure.Messaging;
using HospitalSystem.Infrastructure.Outbox;
using HospitalSystem.Infrastructure.Persistence;
using HospitalSystem.Infrastructure.Repositories;
using HospitalSystem.API.Middleware;
using MassTransit;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// ── Database ─────────────────────────────────────────────────────────────────
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseInMemoryDatabase("HospitalDb"));
// For production swap to:
// options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection"))

// ── Repositories ─────────────────────────────────────────────────────────────
builder.Services.AddScoped<IPatientRepository, PatientRepository>();
builder.Services.AddScoped<IWardRepository, WardRepository>();
builder.Services.AddScoped<IUnitOfWork, UnitOfWork>();
builder.Services.AddScoped<IOutboxRepository, OutboxRepository>();

// ── MediatR + Pipeline Behaviours ────────────────────────────────────────────
builder.Services.AddMediatR(cfg =>
{
    cfg.RegisterServicesFromAssembly(typeof(AdmitPatientCommand).Assembly);
    cfg.AddBehavior(typeof(global::MediatR.IPipelineBehavior<,>), typeof(LoggingBehaviour<,>));
    cfg.AddBehavior(typeof(global::MediatR.IPipelineBehavior<,>), typeof(ValidationBehaviour<,>));
});

builder.Services.AddValidatorsFromAssembly(typeof(AdmitPatientCommand).Assembly);

// ── MassTransit + RabbitMQ ────────────────────────────────────────────────────
// RabbitMQ is free and open source. Run locally with Docker:
//   docker run -d --name rabbitmq -p 5672:5672 -p 15672:15672 rabbitmq:3-management
//   Management UI: http://localhost:15672 (guest/guest)
builder.Services.AddMassTransit(x =>
{
    // Register consumers — MassTransit creates queues/exchanges automatically
    x.AddConsumer<PatientAdmittedConsumer>(cfg =>
    {
        // Retry up to 3 times with exponential backoff before moving to DLQ
        cfg.UseMessageRetry(r =>
            r.Exponential(3,
                TimeSpan.FromSeconds(1),
                TimeSpan.FromSeconds(30),
                TimeSpan.FromSeconds(5)));
    });

    x.UsingRabbitMq((context, cfg) =>
    {
        cfg.Host(builder.Configuration.GetValue<string>("RabbitMq:Host") ?? "localhost",
            builder.Configuration.GetValue<ushort>("RabbitMq:Port", 5672),
            "/",
            h =>
            {
                h.Username(builder.Configuration.GetValue<string>("RabbitMq:Username") ?? "guest");
                h.Password(builder.Configuration.GetValue<string>("RabbitMq:Password") ?? "guest");
            });

        // MassTransit automatically creates exchanges and queues based on consumer registrations
        cfg.ConfigureEndpoints(context);
    });
});

// ── Outbox Worker ─────────────────────────────────────────────────────────────
// Background service that polls OutboxMessages and publishes to RabbitMQ
builder.Services.AddHostedService<OutboxWorker>();

// ── Exception Handling ────────────────────────────────────────────────────────
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
builder.Services.AddProblemDetails();

builder.Services.AddControllers();
builder.Services.AddOpenApi();

var app = builder.Build();

app.UseExceptionHandler();
app.MapControllers();
app.MapOpenApi();

app.Run();
