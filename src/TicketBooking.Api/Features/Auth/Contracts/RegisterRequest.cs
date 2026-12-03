using System.ComponentModel.DataAnnotations;

namespace TicketBooking.Api.Features.Auth.Contracts
{
    public class RegisterRequest
    {
        [Required, MaxLength(100)] public string Name { get; set; }
        [Required, EmailAddress, MaxLength(256)] public string Email { get; set; }
        [Required, MinLength(12), MaxLength(128)] public string Password { get; set; }
    }
}
