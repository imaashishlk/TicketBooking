using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TicketBooking.Api.Data;
using TicketBooking.Api.Features.Bookings.Contracts;

namespace TicketBooking.Api.Features.Bookings;

[ApiController]
[Route("api/[controller]")]
public class BookingsController(AppDbContext db, IBookingService bookingService) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        var bookings = await db.Bookings.AsNoTracking().ToListAsync();

        return Ok(bookings);
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetById(int id)
    {
        var item = await db.Bookings.FindAsync(id);
        return item is null ? NotFound() : Ok(item);
    }

    [HttpPost]
    public async Task<IActionResult> Create(CreateBookingRequest request, CancellationToken cancellationToken)
    {
        var result = await bookingService.CreateBookingAsync(request, cancellationToken);

        return result.Outcome switch
        {
            BookingOutcome.Success => CreatedAtAction(nameof(GetById), new { id = result.Booking!.Id }, result.Booking),
            BookingOutcome.UserNotFound => NotFound("User not found"),
            BookingOutcome.EventNotFound => NotFound("Event not found"),
            BookingOutcome.SoldOut => Conflict("No tickets available for this event"),
            _ => throw new InvalidOperationException($"Unexpected booking outcome: {result.Outcome}")
        };
    }
}
