using FluentValidation;
using HospitalSystem.Application.Behaviours;
using HospitalSystem.Application.Commands;
using HospitalSystem.Application.Interfaces;
using HospitalSystem.Application.Sagas;
using HospitalSystem.Domain.Interfaces;
using HospitalSystem.Infrastructure.Http;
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
// For production: options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection"))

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

// ── Session 10: Polly Resilience — External HTTP Clients ─────────────────────
// Each external service gets its own typed HttpClient with its own pipeline.
// Pipeline order (outermost → innermost): Bulkhead → CircuitBreaker → Retry → Timeout
//
// IMPORTANT: Circuit breaker state is IN-PROCESS MEMORY.
// In horizontal scaling (multiple instances), each instance has independent state.
// Fix for distributed circuit breaker: Redis shared state (Session 11).
builder.Services
    .AddHttpClient<IInsuranceServiceClient, InsuranceServiceClient>(client =>
    {
        client.BaseAddress = new Uri(
            builder.Configuration["ExternalServices:InsuranceService:BaseUrl"]
            ?? "http://localhost:5100");
    })
    .AddInsuranceServiceResilience();   // ← Polly pipeline defined in ResiliencePipelines.cs

// ── MassTransit + RabbitMQ + Saga State Machine ───────────────────────────────
// docker compose up -d   →   starts RabbitMQ
// http://localhost:15672  →  management UI (guest/guest)
builder.Services.AddMassTransit(x =>
{
    // Session 8 — patient admitted consumer
    x.AddConsumer<PatientAdmittedConsumer>(cfg =>
    {
        cfg.UseMessageRetry(r =>
            r.Exponential(3,
                TimeSpan.FromSeconds(1),
                TimeSpan.FromSeconds(30),
                TimeSpan.FromSeconds(5)));
    });

    // Session 9 — saga step consumers
    x.AddConsumer<AssignWardCommandConsumer>();
    x.AddConsumer<ReleaseWardCommandConsumer>();
    x.AddConsumer<CheckInsuranceCommandConsumer>();

    // Session 9 — saga state machine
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
