namespace QLKTX.Core.Entities;

public static class RoomStatusTransitions
{
    private static readonly IReadOnlyDictionary<RoomStatus, RoomStatus[]> Allowed =
        new Dictionary<RoomStatus, RoomStatus[]>
        {
            [RoomStatus.Available] = new[] { RoomStatus.Occupied, RoomStatus.Maintenance, RoomStatus.Locked },
            [RoomStatus.Occupied] = new[] { RoomStatus.Available },
            [RoomStatus.Maintenance] = new[] { RoomStatus.Available },
            [RoomStatus.Locked] = new[] { RoomStatus.Available }
        };

    public static bool CanTransition(RoomStatus from, RoomStatus to)
        => from == to || (Allowed.TryGetValue(from, out var targets) && targets.Contains(to));

    public static IReadOnlyList<RoomStatus> GetNextStatuses(RoomStatus from)
        => Allowed.TryGetValue(from, out var targets) ? targets : Array.Empty<RoomStatus>();

    public static string ToDisplayName(this RoomStatus status) => status switch
    {
        RoomStatus.Available => "Trống",
        RoomStatus.Occupied => "Đang ở",
        RoomStatus.Maintenance => "Bảo trì",
        RoomStatus.Locked => "Khóa",
        _ => status.ToString()
    };
}
