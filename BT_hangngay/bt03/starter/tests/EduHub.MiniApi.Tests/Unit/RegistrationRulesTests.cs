using EduHub.MiniApi.Rules;

namespace EduHub.MiniApi.Tests.Unit;

/// <summary>3.1: unit tests for the pure rules in RegistrationRules (no database, no HTTP).</summary>
public class RegistrationRulesTests
{
    // Example (given): one [Fact] written with the AAA pattern.
    [Fact]
    public void HasSeat_KhoaConCho_TraTrue()
    {
        // Arrange
        const int capacity = 30;
        const int active = 10;

        // Act
        var result = RegistrationRules.HasSeat(capacity, active);

        // Assert
        Assert.True(result);
    }

    // TODO(bt03-3.1): write at least 6 more cases, using both [Fact] and [Theory] + [InlineData]:
    //   - HasSeat at the boundaries (capacity - 1, capacity, more than capacity)
    //   - CanChangeStatus: allowed and forbidden transitions (a cancelled registration cannot change)
    //   - IsValidTargetStatus: valid values, wrong case, empty string, null
    //   Name tests as Method_Situation_Result, e.g. HasSeat_KhoaDaDay_TraFalse.
    [Fact]
    public void HasSeat_KhoaDaDay_TraFalse()
    {
        // Arrange
        const int capacity = 2;
        const int active = 2;

        // Act
        var result = RegistrationRules.HasSeat(capacity, active);

        // Assert
        Assert.False(result);
    }

    [Theory]
    [InlineData(30, 0, true)]
    [InlineData(30, 29, true)]
    [InlineData(30, 30, false)]
    [InlineData(2, 3, false)]
    public void HasSeat_TraDungKetQua(int capacity, int active, bool expected)
    {
        Assert.Equal(expected, RegistrationRules.HasSeat(capacity, active));
    }

    [Theory]
    [InlineData("pending", "confirmed", true)]
    [InlineData("pending", "cancelled", true)]
    [InlineData("confirmed", "cancelled", true)]
    [InlineData("confirmed", "pending", false)]
    [InlineData("cancelled", "confirmed", false)]
    [InlineData("cancelled", "pending", false)]
    [InlineData("pending", "pending", false)]
    [InlineData("confirmed", "confirmed", false)]
    public void CanChangeStatus_TraDungKetQua(string from, string to, bool expected)
    {
        Assert.Equal(expected, RegistrationRules.CanChangeStatus(from, to));
    }

    [Theory]
    [InlineData("confirmed", true)]
    [InlineData("cancelled", true)]
    [InlineData("pending", false)]
    [InlineData("CONFIRMED", false)]
    [InlineData("", false)]
    [InlineData(null, false)]
    public void IsValidTargetStatus_TraDungKetQua(string? status, bool expected)
    {
        Assert.Equal(expected, RegistrationRules.IsValidTargetStatus(status));
    }
}
