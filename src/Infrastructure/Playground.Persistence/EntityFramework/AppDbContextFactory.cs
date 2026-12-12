namespace Playground.Persistence.EntityFramework;

using System.IO;
using Microsoft.Extensions.Configuration;
using Utils.Helpers;

internal sealed class AppDbContextFactory : IDesignTimeDbContextFactory<AppDbContext>
{
    public AppDbContext CreateDbContext(string[] args)
    {
        var configurationPath = Directory.GetCurrentDirectory();

        if (!File.Exists(Path.Combine(configurationPath, "appsettings.json")))
        {
            configurationPath = Path.GetFullPath(Path.Combine(configurationPath, "..", "..", "Web", "Playground.API"));
        }

        var configuration = ConfigurationHelper.BuildConfigurationRoot(args, configurationPath);
        var connectionString = configuration.GetConnectionString("DefaultConnection");
        var optionsBuilder = new DbContextOptionsBuilder<AppDbContext>().UseSqlServer(connectionString);

        return new AppDbContext(optionsBuilder.Options);
    }
}