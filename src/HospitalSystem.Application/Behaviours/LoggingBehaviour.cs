using System.Diagnostics;
using MediatR;
using Microsoft.Extensions.Logging;

namespace HospitalSystem.Application.Behaviours;

public class LoggingBehaviour<TRequest, TResponse>
    : IPipelineBehavior<TRequest, TResponse>
    where TRequest : IRequest<TResponse>
{
    private readonly ILogger<LoggingBehaviour<TRequest, TResponse>> _logger;

    public LoggingBehaviour(ILogger<LoggingBehaviour<TRequest, TResponse>> logger)
    {
        _logger = logger;
    }

    public async Task<TResponse> Handle(
        TRequest request,
        RequestHandlerDelegate<TResponse> next,
        CancellationToken cancellationToken)
    {
        var requestName = typeof(TRequest).Name;
        _logger.LogInformation("Handling {RequestName}", requestName);

        var sw = Stopwatch.StartNew();
        TResponse response;

        try
        {
            response = await next();
        }
        catch (OperationCanceledException)
        {
            sw.Stop();
            _logger.LogInformation("{RequestName} was cancelled after {Ms}ms", requestName, sw.ElapsedMilliseconds);
            throw;
        }
        catch (Exception ex)
        {
            sw.Stop();
            _logger.LogError(ex, "{RequestName} failed after {Ms}ms", requestName, sw.ElapsedMilliseconds);
            throw;
        }

        sw.Stop();
        _logger.LogInformation("{RequestName} handled in {Ms}ms", requestName, sw.ElapsedMilliseconds);
        return response;
    }
}
