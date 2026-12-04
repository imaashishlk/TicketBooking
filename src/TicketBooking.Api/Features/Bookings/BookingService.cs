using Azure.Core;
using Microsoft.EntityFrameworkCore;
using System.Threading.Tasks.Sources;
using TicketBooking.Api.Data;
using TicketBooking.Api.Features.Bookings.Contracts;

namespace TicketBooking.Api.Features.Bookings
{
    public class BookingService(AppDbContext db) : IBookingService
    {
        public async Task<BookingResult> CreateBookingAsync(int userId, CreateBookingRequest request, CancellationToken cancellationToken)
        {
            var userExists = await db.Users.AnyAsync(u => u.Id == userId, cancellationToken);
            if (!userExists) return new BookingResult(BookingOutcome.UserNotFound);

            // event is reserved keyword, so using @event to avoid naming conflict
            var @event = await db.Events.AnyAsync(e => e.Id == request.EventId, cancellationToken);
            if (!@event) return new BookingResult(BookingOutcome.EventNotFound);

            // Begin transaction (explicitly) to ensure that the booking creation and ticket availability update are atomic.
            await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);

            var rowsAffected = await db.Events
                            .Where(e => e.Id == request.EventId && e.AvailableTickets > 0)
                            .ExecuteUpdateAsync(e => e.SetProperty(ev => ev.AvailableTickets,
                                ev => ev.AvailableTickets - 1), cancellationToken);

            if (rowsAffected == 0) return new BookingResult(BookingOutcome.SoldOut);

            var booking = new Booking
            {
                UserId = userId,
                EventId = request.EventId,
                Status = "Confirmed",
                CreatedAtUtc = DateTime.UtcNow
            };

            db.Bookings.Add(booking);

            await db.SaveChangesAsync(cancellationToken);

            await transaction.CommitAsync(cancellationToken);

            return new BookingResult(BookingOutcome.Success, booking);
        }
    }
}
