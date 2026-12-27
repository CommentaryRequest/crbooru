using CRbooru.Services;

namespace CRbooru.Extensions;

public static class LoggerExtensions
{
    extension(ILogger logger)
    {
        public void LogServiceResult(ServiceResult result, string operation)
        {
            if (result.Success) {
                return;
            }

            if (result.Message == null) {
                logger.LogDebug("{Operation} failed ({Status})", operation, result.Status);
            } else {
                logger.LogDebug("{Operation} failed ({Status}): {Message}", operation, result.Status, result.Message);
            }
        }

        public void LogServiceResult<T>(ServiceResult<T> result, string operation) where T : notnull
        {
            LogServiceResult(logger, ServiceResult.Fail(result.Status, result.Message), operation);
        }
    }
}