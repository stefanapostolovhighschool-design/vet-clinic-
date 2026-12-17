namespace VetClinic.Services.Common;

/// <summary>
/// Thrown when an operation breaks a rule of the clinic (for example a taken time slot).
/// The message is shown to the user, so it is written in Bulgarian.
/// </summary>
public class BusinessRuleException : Exception
{
    public BusinessRuleException(string message)
        : base(message)
    {
    }
}
