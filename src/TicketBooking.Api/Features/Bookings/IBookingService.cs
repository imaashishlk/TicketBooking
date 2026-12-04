using TicketBooking.Api.Features.Bookings.Contracts;

namespace TicketBooking.Api.Features.Bookings
{
    public interface IBookingService
    {
        Task<BookingResult> CreateBookingAsync(int userId, CreateBookingRequest request, CancellationToken cancellationToken);
    }
}
