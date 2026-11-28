using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Http.Json;
using System.Text;
using TicketBooking.Api.Data;

namespace TicketBooking.Tests.Integration
{
    public class Bookingtests : IClassFixture<TestWebApplicationFactory>
    {
        private readonly TestWebApplicationFactory _factory;
        public Bookingtests(TestWebApplicationFactory factory)
        {
            _factory = factory;
        }

        [Fact]
        public async Task Database_ShouldConnectToTestDatabase()
        {
            // Arrange
            using var scope = _factory.Services.CreateScope();

            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

            // Assert database connection string is set to the test database
            Assert.Equal("TicketBooking_Test", db.Database.GetDbConnection().Database);

            // Act
            await db.Database.MigrateAsync();

            var canConnect = await db.Database.CanConnectAsync();

            // Assert
            Assert.True(canConnect, "Database should be able to connect to the test dataset.");
        }

        [Fact]
        public async Task CreateBooking_WhenUserDoesNotExist_ReturnsNotFound()
        {
            // Arrange
            using var client = _factory.CreateClient();

            var request = new
            {
                UserId = int.MaxValue,
                EventId = 1
            };

            // Act
            var response = await client.PostAsJsonAsync("/api/bookings", request);

            // Assert
            Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);

            var message = await response.Content.ReadAsStringAsync();

            Assert.Contains("User not found", message);
        }

    }
}
