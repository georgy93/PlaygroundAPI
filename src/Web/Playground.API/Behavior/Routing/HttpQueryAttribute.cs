namespace Playground.API.Behavior.Routing;

using Microsoft.AspNetCore.Mvc.Routing;

[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, AllowMultiple = true, Inherited = true)]
public sealed class HttpQueryAttribute(string template) : HttpMethodAttribute([Microsoft.AspNetCore.Http.HttpMethods.Query], template);