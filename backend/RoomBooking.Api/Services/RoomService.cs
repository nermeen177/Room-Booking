using Microsoft.EntityFrameworkCore;
using RoomBooking.Api.Data;
using RoomBooking.Api.Dtos;

namespace RoomBooking.Api.Services;

public class RoomService(AppDbContext db) : IRoomService
{
    public async Task<IReadOnlyList<RoomResponse>> GetAllAsync(CancellationToken cancellationToken)
    {
        var rooms = await db.Rooms
            .AsNoTracking()
            .OrderBy(r => r.Floor)
            .ThenBy(r => r.Name)
            .ToListAsync(cancellationToken);

        return rooms.Select(r => r.ToResponse()).ToList();
    }
}
