using Azure.Core;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Http.Json;
using System.Text;
using TicketBooking.Api.Data;
using TicketBooking.Api.Features.Events;
using TicketBooking.Api.Features.Users;
using TicketBooking.Tests.Infrastructure;

namespace TicketBooking.Tests.Integration
{
    public class BookingTests : IClassFixture<TestWebApplicationFactory>
    {
        private readonly TestWebApplicationFactory _factory;
        public BookingTests(TestWebApplicationFactory factory)
        {
            _factory = factory;
        }

        private async Task<int> CreateUserAsync()
        {
            using var scope = _factory.Services.CreateScope();

            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

            var user = new User
            {
                Name = "Test User",
                Email = $"test={Guid.NewGuid()}@example.com"
            };

            db.Users.Add(user);
            await db.SaveChangesAsync();

            return user.Id;
        }

        private async Task<int> CreateEventAsync(int availableTickets)
        {
            using var scope = _factory.Services.CreateScope();
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

            var @event = new Event
            {
                Name = "Test Event",
                AvailableTickets = availableTickets,
                TotalTickets = availableTickets,
                StartsAtUtc = DateTime.UtcNow.AddDays(1)
            };

            db.Events.Add(@event);
            await db.SaveChangesAsync();

            return @event.Id;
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
            using var scope = _factory.Services.CreateScope();

            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

            // Preparing the test data: creating an event and using a non-existent user ID
            var userId = int.MaxValue; // Assuming this ID does not exist in the test database
            var eventId = await CreateEventAsync(availableTickets: 10);

            var request = new
            {
                UserId = userId,
                EventId = eventId
            };

            // Act
            var response = await client.PostAsJsonAsync("/api/bookings", request);

            // Assert
            Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);

            var message = await response.Content.ReadAsStringAsync();

            Assert.Contains("User not found", message);

            // Assert database state: check if the booking was not created
            var bookingExists = await db.Bookings.AnyAsync(b => b.UserId == userId && b.EventId == eventId);
            Assert.False(bookingExists, "Booking should not exist for a non-existent user.");
        }

        [Fact]
        public async Task CreateBooking_WhenEventDoesNotExist_ReturnsNotFound()
        {
            // Arrange
            using var client = _factory.CreateClient();
            using var scope = _factory.Services.CreateScope();

            using var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

            // Preparing the test data: creating a user and using a non-existent event ID
            var userId = await CreateUserAsync();
            const int nonExistentEventId = int.MaxValue; // Assuming this ID does not exist in the test database

            // Creating the request payload
            var request = new
            {
                UserId = userId,
                EventId = nonExistentEventId
            };

            // Act
            var response = await client.PostAsJsonAsync("/api/bookings", request);

            var message = await response.Content.ReadAsStringAsync();

            // Debugging output for better visibility in case of test failures
            Assert.True(
                response.StatusCode == HttpStatusCode.NotFound,
                $"Expected 404, received {(int)response.StatusCode}. Body: {message}");

            // Assert
            Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);

            Assert.Contains("Event not found", message);

            // Assert database state: check if the booking was not created
            var bookingExists = await db.Bookings.AnyAsync(b => b.UserId == userId && b.EventId == nonExistentEventId);
            Assert.False(bookingExists, "Booking should not exist for a non-existent event.");
        }

        [Fact]
        public async Task CreateBooking_WhenTicketsAvailable_ReturnsCreated()
        {
            // Arrange
            using var client = _factory.CreateClient();

            // Preparing the test data: creating a user and an event with available tickets
            var userId = await CreateUserAsync();
            var eventId = await CreateEventAsync(availableTickets: 10);

            var request = new
            {
                UserId = userId,
                EventId = eventId
            };

            // Act
            var response = await client.PostAsJsonAsync("/api/bookings", request);

            // Assert
            Assert.Equal(HttpStatusCode.Created, response.StatusCode);

            // Assert database state: check if the booking was created and the available tickets were decremented
            using var scope = _factory.Services.CreateScope();

            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

            // Booking should exist
            var booking = await db.Bookings.SingleAsync(b => b.UserId == userId && b.EventId == eventId);

            Assert.Equal("Confirmed", booking.Status);

            // Available tickets should be decremented
            var @event = await db.Events.FindAsync(eventId);

            Assert.NotNull(@event);
            Assert.Equal(9, @event.AvailableTickets);
        }

        [Fact]
        public async Task CreateBooking_WhenEventTicketIsNotAvailable_ReturnsConflict()
        {
            // Arrange
            using var client = _factory.CreateClient();

            // Preparing the test data: creating a user and an event with 0 available tickets
            var userId = await CreateUserAsync();
            var eventId = await CreateEventAsync(availableTickets: 0);

            var request = new
            {
                UserId = userId,
                EventId = eventId
            };

            // Act
            var response = await client.PostAsJsonAsync("/api/bookings", request);

            // Assert
            Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);

            // Assert database state: check if the booking was created and the available tickets were decremented
            using var scope = _factory.Services.CreateScope();

            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

            // Available tickets should be zero, so booking should not be created
            var @event = await db.Events.FindAsync(eventId);

            Assert.NotNull(@event);
            Assert.Equal(0, @event.AvailableTickets);

            // Booking should not exist
            var bookingExists = await db.Bookings.AnyAsync(b => b.EventId == eventId && b.UserId == userId);

            Assert.False(bookingExists, "Booking should not be created when tickets are not available.");
        }

        [Fact]
        public async Task CreateBooking_WhenSavingFails_RollsBackTransaction()
        {
            // Arrange
            var userId = await CreateUserAsync();
            var eventId = await CreateEventAsync(availableTickets: 10);

            var interceptor = new BookingFailureInterceptor();

            // Create a custom WebApplicationFactory that injects the interceptor into the DbContext
            // This allows us to simulate a failure during the SaveChangesAsync call
            using var failureFactory = _factory.WithWebHostBuilder(builder =>
            {
                builder.ConfigureTestServices(services =>
                {
                    services.ConfigureDbContext<AppDbContext>(options =>
                    {
                        options.AddInterceptors(interceptor);
                    }
                    );
                });
            });

            using var client = failureFactory.CreateClient(
                new WebApplicationFactoryClientOptions
                {
                    BaseAddress = new Uri("http://localhost")
                });

            var request = new
            {
                UserId = userId,
                EventId = eventId
            };

            // Act
            var exception = await Assert.ThrowsAsync<InvalidOperationException>(
                () => client.PostAsJsonAsync("/api/bookings", request));

            // Assert failure
            Assert.Equal("Simulated booking failure.", exception.Message);
            Assert.True(interceptor.WasTriggered, "Interceptor should have been triggered during SaveChangesAsync.");

            // Assert database state: check if the booking was not created and the available tickets were not decremented
            using var scope = _factory.Services.CreateScope();

            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

            var @event = await db.Events.FindAsync(eventId);

            Assert.NotNull(@event);
            Assert.Equal(10, @event.AvailableTickets);

            var bookingExists = await db.Bookings.AnyAsync(b => b.EventId == eventId && b.UserId == userId);

            Assert.False(bookingExists, "Booking should not be created when SaveChangesAsync fails.");
        }

    }
}
