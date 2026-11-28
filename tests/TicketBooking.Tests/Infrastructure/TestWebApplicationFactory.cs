using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using System;
using System.Collections.Generic;
using System.Text;

namespace TicketBooking.Tests.Integration
{
    public class TestWebApplicationFactory : WebApplicationFactory<Program>
    {
        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseEnvironment("Testing");

            // Override the connection string for testing purposes
            builder.ConfigureAppConfiguration((context, config) =>
            {
                // Add an in-memory configuration source to override the connection string
                config.AddInMemoryCollection(
                    new Dictionary<string, string?>
                    {
                        ["ConnectionStrings:DefaultConnection"] =
                            "Server=(localdb)\\MSSQLLocalDB;Database=TicketBooking_Test;Trusted_Connection=True;TrustServerCertificate=True"
                    }
                );
            });
        }
    }
}
