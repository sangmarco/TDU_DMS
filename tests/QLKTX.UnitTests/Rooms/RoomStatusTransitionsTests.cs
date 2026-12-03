using FluentAssertions;
using QLKTX.Application.Rooms.DTOs;
using QLKTX.Core.Entities;

namespace QLKTX.UnitTests.Rooms;

public class RoomStatusTransitionsTests
{
    [Theory]
    [InlineData(RoomStatus.Available, RoomStatus.Occupied, true)]
    [InlineData(RoomStatus.Available, RoomStatus.Maintenance, true)]
    [InlineData(RoomStatus.Available, RoomStatus.Locked, true)]
    [InlineData(RoomStatus.Occupied, RoomStatus.Available, true)]
    [InlineData(RoomStatus.Occupied, RoomStatus.Maintenance, false)]
    [InlineData(RoomStatus.Maintenance, RoomStatus.Available, true)]
    [InlineData(RoomStatus.Maintenance, RoomStatus.Occupied, false)]
    [InlineData(RoomStatus.Locked, RoomStatus.Available, true)]
    [InlineData(RoomStatus.Locked, RoomStatus.Occupied, false)]
    public void CanTransition_MatchesStateMachine(RoomStatus from, RoomStatus to, bool expected)
    {
        RoomStatusTransitions.CanTransition(from, to).Should().Be(expected);
    }

    [Fact]
    public void SameStatus_IsAlwaysAllowed()
    {
        foreach (var status in Enum.GetValues<RoomStatus>())
        {
            RoomStatusTransitions.CanTransition(status, status).Should().BeTrue();
        }
    }
}
