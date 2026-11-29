using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Text;
using TicketBooking.Api.Features.Bookings;

namespace TicketBooking.Tests.Infrastructure
{
    public class BookingFailureInterceptor : SaveChangesInterceptor
    {
        public bool WasTriggered { get; private set; }

        // Override the SavingChangesAsync method to simulate a failure when saving a Booking entity
        // This method is called before the changes are saved to the database
        public override ValueTask<InterceptionResult<int>> SavingChangesAsync (
            DbContextEventData eventData,
            InterceptionResult<int> result,
            CancellationToken cancellationToken = default)
        {
            var context = eventData.Context;

            if (context == null) return base.SavingChangesAsync(eventData, result, cancellationToken);

            // Check if the entity state is Added for Booking entities
            var hasBooking = context.ChangeTracker.Entries<Booking>().Any(e => e.State == EntityState.Added) == true;

            // If a Booking entity is being added, simulate a failure by throwing an exception
            if (hasBooking)
            {
                WasTriggered = true;

                throw new InvalidOperationException("Simulated booking failure.");
            }

            return base.SavingChangesAsync(eventData, result, cancellationToken);
        }

    }
}
