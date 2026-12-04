namespace TicketBooking.Api.Features.Auth.Contracts
{
    public record RegisterResponse(
        int id,
        string Name,
        string Email
    );
}
