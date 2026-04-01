using HealthcareAppointmentSystem.Data;
using HealthcareAppointmentSystem.Models;
using Microsoft.Extensions.DependencyInjection;
using System.Net.Http.Headers;
using System.Net.Http.Json;

namespace HealthcareAppointmentSystem.Tests.Infrastructure;

public abstract class TestBase : IDisposable
{
    protected readonly TestWebApplicationFactory Factory;
    protected readonly HttpClient Client;
    protected readonly AppDbContext Db;
    protected TestUsers Users = null!;

    protected TestBase()
    {
        Factory = new TestWebApplicationFactory();
        Client = Factory.CreateClient();

        var scope = Factory.Services.CreateScope();
        Db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        Users = SeedData.Seed(Db);
    }

    protected void AuthorizeAs(User user)
    {
        var token = JwtTokenHelper.GenerateToken(user);
        Client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
    }

    protected void ClearAuth()
    {
        Client.DefaultRequestHeaders.Authorization = null;
    }

    public void Dispose()
    {
        Db.Dispose();
        Client.Dispose();
        Factory.Dispose();
    }
}
