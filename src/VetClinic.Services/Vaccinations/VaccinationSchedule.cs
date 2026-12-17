namespace VetClinic.Services.Vaccinations;

public static class VaccinationSchedule
{
    /// <summary>
    /// Date of the next dose: the day the vaccine was given plus its validity in months.
    /// When the target month is shorter (e.g. 31 Jan + 1 month, 29 Feb + 12 months),
    /// the result is the last day of that month.
    /// </summary>
    public static DateOnly CalculateNextDueDate(DateOnly administeredOn, int validityMonths)
    {
        if (validityMonths < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(validityMonths), "Validity must be at least one month.");
        }

        return administeredOn.AddMonths(validityMonths);
    }
}
