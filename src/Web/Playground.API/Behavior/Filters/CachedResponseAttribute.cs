namespace Playground.API.Behavior.Filters;

using Application.Interfaces;
using System.Net.Mime;
using Utils.Extensions;

[AttributeUsage(validOn: AttributeTargets.Class | AttributeTargets.Method)]
internal sealed class CachedResponseAttribute : TypeFilterAttribute
{
    public CachedResponseAttribute(int timeToLiveSeconds) : base(typeof(CachedResponseAttributeImplementation))
    {
        Arguments = [timeToLiveSeconds];
    }

    internal sealed class CachedResponseAttributeImplementation : IAsyncActionFilter
    {
        private readonly int _timeToLiveSeconds;
        private readonly IResponseCacheService _cacheService;

        public CachedResponseAttributeImplementation(int timeToLiveSeconds, IResponseCacheService cacheService)
        {
            _cacheService = cacheService;
            _timeToLiveSeconds = timeToLiveSeconds;
        }

        public async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
        {
            // Before action

            var cacheKey = context.HttpContext.GenerateCacheKeyFromRequest();
            var cancellationToken = context.HttpContext.RequestAborted;
            var cachedResponse = await _cacheService.GetCachedResponseAsync(cacheKey, cancellationToken);

            if (IResponseCacheService.IsValidResponse(cachedResponse))
            {
                context.Result = CreateOkContentResult(cachedResponse);
                return;
            }

            var executedContext = await next();

            // After action

            if (executedContext.Result is OkObjectResult okObjectResult)
            {
                await _cacheService.CacheResponseAsync(cacheKey, okObjectResult.Value, TimeSpan.FromSeconds(_timeToLiveSeconds), cancellationToken);
            }
        }

        // TODO: Use other return type
        private static ContentResult CreateOkContentResult(string data) => new()
        {
            Content = data,
            ContentType = MediaTypeNames.Application.Json,
            StatusCode = StatusCodes.Status200OK
        };
    }
}