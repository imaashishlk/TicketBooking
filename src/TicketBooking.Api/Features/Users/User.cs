using Microsoft.AspNetCore.Identity;

namespace TicketBooking.Api.Features.Users;

public class User : IdentityUser<int>
{
    public string Name { get; set; } = null!;
}