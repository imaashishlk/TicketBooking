using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TicketBooking.Api.Data;
using TicketBooking.Api.Features.Auth;
using TicketBooking.Api.Features.Bookings.Contracts;

namespace TicketBooking.Api.Features.Bookings;

[ApiController]
[Route("api/[controller]")]
public class BookingsController(AppDbContext db, IBookingService bookingService) : ControllerBase
{
    [Authorize]
    [HttpGet]
    public async Task<IActionResult> GetAll(CancellationToken cancellationToken)
    {
        // Extract the user ID from the JWT claims
        var subject = User.FindFirst("sub")?.Value;

        //  Validate the extracted user ID
        if (!int.TryParse(subject, out var userId) || userId <= 0)
            return Unauthorized();

        var query = db.Bookings.AsNoTracking().AsQueryable();

        // If the user is not an admin, filter bookings to only those made by the user
        if (!User.IsInRole(AppRoles.Admin))
        {
            query = query.Where(b => b.UserId == userId);
        }

        var bookings = await query.ToListAsync(cancellationToken);

        return Ok(bookings);
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetById(int id, CancellationToken cancellationToken)
    {
        // Extract the user ID from the JWT claims
        var subject = User.FindFirst("sub")?.Value;

        //  Validate the extracted user ID
        if (!int.TryParse(subject, out var userId) || userId <= 0)
            return Unauthorized();

        var isAdmin = User.IsInRole(AppRoles.Admin);

        var booking = await db.Bookings
                                .AsNoTracking()
                                .FirstOrDefaultAsync(b =>
                                    b.Id == id &&
                                    (b.UserId == userId || isAdmin),
                                    cancellationToken);

        if (booking is null)
            return NotFound();

        return Ok(booking);
    }

    [HttpPost]
    public async Task<IActionResult> Create(CreateBookingRequest request, CancellationToken cancellationToken)
    {
        // Extract the user ID from the JWT claims
        var subject = User.FindFirst("sub")?.Value;

        //  Validate the extracted user ID
        if (!int.TryParse(subject, out var userId) || userId <= 0)
            return Unauthorized();

        var result = await bookingService.CreateBookingAsync(userId, request, cancellationToken);

        return result.Outcome switch
        {
            BookingOutcome.Success => CreatedAtAction(nameof(GetById), new { id = result.Booking!.Id }, result.Booking),
            BookingOutcome.UserNotFound => Unauthorized(),
            BookingOutcome.EventNotFound => NotFound("Event not found"),
            BookingOutcome.SoldOut => Conflict("No tickets available for this event"),
            _ => throw new InvalidOperationException($"Unexpected booking outcome: {result.Outcome}")
        };
    }
}
