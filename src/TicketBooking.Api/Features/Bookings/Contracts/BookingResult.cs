namespace TicketBooking.Api.Features.Bookings.Contracts
{
    public record BookingResult (
        BookingOutcome Outcome,
        Booking? Booking = null
    );
}
