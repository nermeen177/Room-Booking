using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using RoomBooking.Api.Dtos;
using RoomBooking.Api.Services;

namespace RoomBooking.Api.Controllers;

[ApiController]
[Route("api/rooms")]
[Produces("application/json")]
public class RoomsController(IRoomService roomService, IBookingService bookingService) : ControllerBase
{
    /// <summary>Lists all rooms.</summary>
    [HttpGet]
    [ProducesResponseType<IReadOnlyList<RoomResponse>>(StatusCodes.Status200OK)]
    public async Task<IActionResult> GetRooms(CancellationToken cancellationToken) =>
        Ok(await roomService.GetAllAsync(cancellationToken));

    /// <summary>
    /// Finds rooms that are free for a time slot (local times, e.g. 2030-01-07T10:00:00)
    /// and have at least the given capacity.
    /// </summary>
    [HttpGet("available")]
    [ProducesResponseType<IReadOnlyList<RoomResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> GetAvailableRooms(
        [FromQuery, Required] DateTime? start,
        [FromQuery, Required] DateTime? end,
        [FromQuery, Range(1, int.MaxValue, ErrorMessage = "Minimum capacity must be at least 1.")] int minCapacity = 1,
        CancellationToken cancellationToken = default) =>
        Ok(await roomService.GetAvailableAsync(start!.Value, end!.Value, minCapacity, cancellationToken));

    /// <summary>Lists a room's bookings for one day (date as yyyy-MM-dd), ordered by start time.</summary>
    [HttpGet("{id:int}/bookings")]
    [ProducesResponseType<IReadOnlyList<BookingResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetRoomBookings(
        int id, [FromQuery, Required] DateOnly? date, CancellationToken cancellationToken) =>
        Ok(await bookingService.GetForRoomOnDateAsync(id, date!.Value, cancellationToken));
}
