namespace CourseWaitlist.Tests;

/// <summary>
/// Ready-made learners for tests. Names are fictional.
/// </summary>
internal static class TestLearners
{
    /// <summary>Immediate joiner with 85%. Meets both rules.</summary>
    public static Learner Eligible(string id) => new(id, 85m, true);

    /// <summary>Immediate joiner with 60%. Can join the waitlist but fails the enrollment rule.</summary>
    public static Learner LowScore(string id) => new(id, 60m, true);

    /// <summary>Not an immediate joiner, with 90%. Fails both rules.</summary>
    public static Learner NotImmediateJoiner(string id) => new(id, 90m, false);

    /// <summary>Immediate joiner with no score recorded.</summary>
    public static Learner NoScore(string id) => new(id, null, true);
}