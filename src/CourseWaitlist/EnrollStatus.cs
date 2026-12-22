namespace CourseWaitlist;

/// <summary>Outcome of an enroll request.</summary>
public enum EnrollStatus
{
    /// <summary>The learner now holds a seat.</summary>
    Enrolled,

    /// <summary>The course is full, so the learner was added to the end of the waitlist.</summary>
    Waitlisted,

    /// <summary>The learner already holds a seat. Nothing changed.</summary>
    AlreadyEnrolled,

    /// <summary>The learner is already on the waitlist. Nothing changed.</summary>
    AlreadyWaitlisted,

    /// <summary>The learner does not meet the rule. Nothing changed.</summary>
    NotEligible,

    /// <summary>The request was missing or had a blank learner id. Nothing changed.</summary>
    InvalidRequest
}

/// <summary>Outcome of a drop request.</summary>
public enum DropStatus
{
    /// <summary>The learner was enrolled and has been dropped.</summary>
    Dropped,

    /// <summary>The learner is not enrolled. Nothing changed.</summary>
    NotEnrolled,

    /// <summary>The learner id was missing or blank. Nothing changed.</summary>
    InvalidRequest
}

/// <summary>Result of an enroll request.</summary>
public sealed record EnrollResult(EnrollStatus Status);

/// <summary>Result of a drop request.</summary>
/// <param name="Status">What happened to the drop request.</param>
/// <param name="PromotedLearnerId">The learner who took the freed seat, or null if nobody did.</param>
/// <param name="RemovedFromWaitlist">Learners removed from the waitlist for failing the enrollment rule.</param>
public sealed record DropResult(
    DropStatus Status,
    string? PromotedLearnerId,
    IReadOnlyList<string> RemovedFromWaitlist)
{
    /// <summary>Builds a result for a refused request, where nothing changed.</summary>
    public static DropResult Refused(DropStatus status) =>
        new(status, null, Array.Empty<string>());
}