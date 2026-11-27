namespace Playground.API.Behavior.Filters;

using Application.Interfaces;
using Utils.Extensions;

public sealed class RemoveCachedResponseAttribute : TypeFilterAttribute
{
    public RemoveCachedResponseAttribute() : base(typeof(RemoveCachedResponseImplementationAttribute)) { }

    public sealed class RemoveCachedResponseImplementationAttribute : ActionFilterAttribute
    {
        private readonly IResponseCacheService _cacheService;

        public RemoveCachedResponseImplementationAttribute(IResponseCacheService cacheService)
        {
            _cacheService = cacheService;
        }

        public override async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
        {
            var key = context.HttpContext.GenerateCacheKeyFromRequest();

            await _cacheService.RemoveCacheResponseAsync(key, context.HttpContext.RequestAborted);

            await next();
        }
    }
}