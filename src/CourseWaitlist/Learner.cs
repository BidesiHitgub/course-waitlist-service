namespace CourseWaitlist;

/// <summary>
/// A learner who wants a seat in the course.
/// The data is supplied with the request and is not changed afterwards.
/// </summary>
/// <param name="Id">Identifies the learner. Must not be blank.</param>
/// <param name="ItSkillPercentage">IT skill score. Null means no score was recorded.</param>
/// <param name="IsImmediateJoiner">Whether the learner can join straight away.</param>
public sealed record Learner(string Id, decimal? ItSkillPercentage, bool IsImmediateJoiner);