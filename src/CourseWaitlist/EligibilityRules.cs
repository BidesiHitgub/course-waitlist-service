namespace CourseWaitlist;

/// <summary>
/// The two eligibility rules from the design specification.
/// </summary>
public static class EligibilityRules
{
    /// <summary>A learner's percentage must be greater than this to be enrolled.</summary>
    public const decimal MinimumItSkillPercentageExclusive = 70m;

    /// <summary>
    /// Enrollment rule: the learner is an immediate joiner and the
    /// IT skill percentage is greater than 70. Exactly 70, or no score, does not qualify.
    /// </summary>
    public static bool MeetsEnrollmentRule(Learner learner) =>
        learner.IsImmediateJoiner
        && learner.ItSkillPercentage is decimal percentage
        && percentage > MinimumItSkillPercentageExclusive;

    /// <summary>
    /// Waitlist rule: the learner is an immediate joiner. The percentage is not checked.
    /// </summary>
    public static bool MeetsWaitlistRule(Learner learner) =>
        learner.IsImmediateJoiner;
}