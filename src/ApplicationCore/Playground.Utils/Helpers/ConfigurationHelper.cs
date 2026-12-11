namespace Playground.Utils.Helpers;

using Microsoft.Extensions.Configuration;
using System.IO;

public static class ConfigurationHelper
{
    public static IConfigurationRoot BuildConfigurationRoot(string[] args) =>
        BuildConfigurationRoot(args, Directory.GetCurrentDirectory());

    public static IConfigurationRoot BuildConfigurationRoot(string[] args, string basePath)
    {
        var envArg = Array.IndexOf(args, "--environment");
        var envFromArgs = envArg >= 0 ? args[envArg + 1] : null;

        var environment = envFromArgs ?? Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT");

        return new ConfigurationBuilder()
            .SetBasePath(basePath)
            .AddEnvironmentVariables()
            .AddCommandLine(args)
            .AddJsonFile("appsettings.json", optional: false, reloadOnChange: true)
            .AddJsonFile($"appsettings.{environment}.json", optional: true, reloadOnChange: true)
            .Build();
    }
}