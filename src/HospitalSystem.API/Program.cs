using FluentValidation;
using HospitalSystem.Application.Behaviours;
using HospitalSystem.Application.Commands;
using HospitalSystem.Application.Sagas;
using HospitalSystem.Domain.Interfaces;
using HospitalSystem.Infrastructure.Messaging;
using HospitalSystem.Infrastructure.Messaging.Consumers;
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
// Note: InMemory DB does not support saga state persistence across restarts.
// For production sagas, use SQL Server or PostgreSQL.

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

// ── MassTransit + RabbitMQ + Saga State Machine ───────────────────────────────
// RabbitMQ: docker compose up -d
// Management UI: http://localhost:15672 (guest/guest)
builder.Services.AddMassTransit(x =>
{
    // ── Session 8 consumers ──────────────────────────────────────────────────
    x.AddConsumer<PatientAdmittedConsumer>(cfg =>
    {
        cfg.UseMessageRetry(r =>
            r.Exponential(3,
                TimeSpan.FromSeconds(1),
                TimeSpan.FromSeconds(30),
                TimeSpan.FromSeconds(5)));
    });

    // ── Session 9 consumers (saga step handlers) ─────────────────────────────
    x.AddConsumer<AssignWardCommandConsumer>();
    x.AddConsumer<ReleaseWardCommandConsumer>();
    x.AddConsumer<CheckInsuranceCommandConsumer>();

    // ── Session 9 saga state machine ─────────────────────────────────────────
    // Saga state persisted to AppDbContext (AdmissionSagaStates table)
    // Each TransitionTo() saves state before sending next command
    x.AddSagaStateMachine<AdmissionSagaMachine, AdmissionSagaState>()
        .EntityFrameworkRepository(r =>
        {
            r.ConcurrencyMode = ConcurrencyMode.Optimistic;
            r.AddDbContext<DbContext, AppDbContext>((provider, optionsBuilder) =>
            {
                optionsBuilder.UseInMemoryDatabase("HospitalDb");
            });
        });

    x.UsingRabbitMq((context, cfg) =>
    {
        cfg.Host(
            builder.Configuration.GetValue<string>("RabbitMq:Host") ?? "localhost",
            builder.Configuration.GetValue<ushort>("RabbitMq:Port", 5672),
            "/",
            h =>
            {
                h.Username(builder.Configuration.GetValue<string>("RabbitMq:Username") ?? "guest");
                h.Password(builder.Configuration.GetValue<string>("RabbitMq:Password") ?? "guest");
            });

        cfg.ConfigureEndpoints(context);
    });
});

// ── Outbox Worker (Session 7+8) ───────────────────────────────────────────────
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
