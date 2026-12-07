using System.Net.Http;
using FactChecker.Api.Data;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace FactChecker.Api.Tests;

public sealed class FactCheckerApiFactory : WebApplicationFactory<Program>
{
    private readonly SqliteConnection _connection = new("Data Source=:memory:");

    public FactCheckerApiFactory()
    {
        _connection.Open();
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.ConfigureServices(services =>
        {
            services.RemoveAll<FactCheckerDbContext>();
            services.RemoveAll<DbContextOptions<FactCheckerDbContext>>();
            services.RemoveAll<IDbContextOptionsConfiguration<FactCheckerDbContext>>();
            services.AddDbContext<FactCheckerDbContext>(options => options.UseSqlite(_connection));
        });
    }

    public new HttpClient CreateClient()
    {
        var client = base.CreateClient();

        using var scope = Services.CreateScope();
        var database = scope.ServiceProvider.GetRequiredService<FactCheckerDbContext>();
        database.Database.EnsureCreated();

        return client;
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);

        if (disposing)
        {
            _connection.Dispose();
        }
    }
}