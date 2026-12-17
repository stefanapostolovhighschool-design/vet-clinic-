using VetClinic.Services.Vaccinations;

namespace VetClinic.Services.Tests;

public class VaccinationScheduleTests
{
    [Theory]
    [InlineData("2026-03-15", 12, "2027-03-15")]
    [InlineData("2026-03-15", 6, "2026-09-15")]
    [InlineData("2026-11-30", 3, "2027-02-28")]
    [InlineData("2026-01-31", 1, "2026-02-28")]
    [InlineData("2028-02-29", 12, "2029-02-28")]
    [InlineData("2027-12-31", 2, "2028-02-29")]
    public void CalculateNextDueDate_AddsValidityMonths(string administeredOn, int months, string expected)
    {
        var result = VaccinationSchedule.CalculateNextDueDate(DateOnly.Parse(administeredOn), months);

        Assert.Equal(DateOnly.Parse(expected), result);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void CalculateNextDueDate_RejectsNonPositiveValidity(int months)
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => VaccinationSchedule.CalculateNextDueDate(new DateOnly(2026, 1, 1), months));
    }
}
