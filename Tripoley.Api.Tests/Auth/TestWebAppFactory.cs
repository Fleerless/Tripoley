using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Tripoley.Api.Auth;
using Tripoley.Api.Rooms;

namespace Tripoley.Api.Tests.Auth;

public sealed class TestWebAppFactory : WebApplicationFactory<Program>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.UseSetting($"{JwtOptions.SectionName}:SigningKey", TestTokens.SigningKey);
        builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<IRoomRegistry>();
            services.AddSingleton<IRoomRegistry>(sp =>
                new InMemoryRoomRegistry(sp.GetRequiredService<TimeProvider>(), TimeSpan.Zero, TimeSpan.Zero));
        });
    }
}
