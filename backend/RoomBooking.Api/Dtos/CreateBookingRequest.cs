using System.ComponentModel.DataAnnotations;
using RoomBooking.Api.Data;

namespace RoomBooking.Api.Dtos;

/// <summary>
/// Times are office-local wall-clock times without an offset, e.g. "2026-12-21T09:00:00".
/// Value types are nullable so a missing field is reported instead of silently defaulting.
/// </summary>
public record CreateBookingRequest
{
    [Required]
    public int? RoomId { get; init; }

    [Required, StringLength(AppDbContext.MaxTextLength)]
    public string Title { get; init; } = string.Empty;

    [Required, StringLength(AppDbContext.MaxTextLength)]
    public string BookedBy { get; init; } = string.Empty;

    [Required]
    public DateTime? StartTime { get; init; }

    [Required]
    public DateTime? EndTime { get; init; }
}
