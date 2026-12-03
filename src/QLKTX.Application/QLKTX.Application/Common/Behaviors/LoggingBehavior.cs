using MediatR;
using Microsoft.Extensions.Logging;

namespace QLKTX.Application.Common.Behaviors;

public class LoggingBehavior<TRequest, TResponse> : IPipelineBehavior<TRequest, TResponse>
    where TRequest : notnull
{
    private readonly ILogger<LoggingBehavior<TRequest, TResponse>> _logger;

    public LoggingBehavior(ILogger<LoggingBehavior<TRequest, TResponse>> logger)
    {
        _logger = logger;
    }

    public async Task<TResponse> Handle(TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken cancellationToken)
    {
        var requestName = typeof(TRequest).Name;
        var requestGuid = Guid.NewGuid().ToString();

        _logger.LogInformation("[{RequestGuid}] Handling {RequestName}: {@Request}", requestGuid, requestName, request);

        var stopwatch = System.Diagnostics.Stopwatch.StartNew();
        TResponse response;
        try
        {
            response = await next();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "[{RequestGuid}] Error handling {RequestName}", requestGuid, requestName);
            throw;
        }
        finally
        {
            stopwatch.Stop();
            _logger.LogInformation("[{RequestGuid}] Handled {RequestName} in {ElapsedMs}ms", requestGuid, requestName, stopwatch.ElapsedMilliseconds);
        }

        return response;
    }
}