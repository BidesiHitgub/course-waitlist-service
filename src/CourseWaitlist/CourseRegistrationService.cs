namespace CourseWaitlist;

/// <summary>
/// Enrollment, drop, and FIFO waitlist promotion for one course offering.
/// Data is kept in memory. Every operation runs under one lock, so concurrent
/// requests cannot exceed capacity or create duplicate records.
/// </summary>
public sealed class CourseRegistrationService
{
    private readonly object _lock = new();
    private readonly List<Learner> _enrolled = new();
    private readonly Queue<Learner> _waitlist = new();

    /// <summary>Creates a service for a course with the given number of seats.</summary>
    /// <exception cref="ArgumentOutOfRangeException">Capacity is less than 1.</exception>
    public CourseRegistrationService(int capacity)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(capacity, 1);
        Capacity = capacity;
    }

    /// <summary>Number of seats in the course.</summary>
    public int Capacity { get; }

    /// <summary>Ids of the enrolled learners, in the order they were enrolled.</summary>
    public IReadOnlyList<string> EnrolledLearnerIds
    {
        get { lock (_lock) { return _enrolled.Select(l => l.Id).ToList(); } }
    }

    /// <summary>Ids of the waitlisted learners, front of the queue first.</summary>
    public IReadOnlyList<string> WaitlistLearnerIds
    {
        get { lock (_lock) { return _waitlist.Select(l => l.Id).ToList(); } }
    }

    /// <summary>Requests a seat for the learner, or a place on the waitlist if the course is full.</summary>
    public EnrollResult Enroll(Learner? learner)
    {
        if (learner is null || string.IsNullOrWhiteSpace(learner.Id))
        {
            return new EnrollResult(EnrollStatus.InvalidRequest);
        }

        lock (_lock)
        {
            if (IsEnrolled(learner.Id))
            {
                return new EnrollResult(EnrollStatus.AlreadyEnrolled);
            }

            if (IsWaitlisted(learner.Id))
            {
                return new EnrollResult(EnrollStatus.AlreadyWaitlisted);
            }

            if (_enrolled.Count < Capacity)
            {
                if (!EligibilityRules.MeetsEnrollmentRule(learner))
                {
                    return new EnrollResult(EnrollStatus.NotEligible);
                }

                _enrolled.Add(learner);
                return new EnrollResult(EnrollStatus.Enrolled);
            }

            if (!EligibilityRules.MeetsWaitlistRule(learner))
            {
                return new EnrollResult(EnrollStatus.NotEligible);
            }

            _waitlist.Enqueue(learner);
            return new EnrollResult(EnrollStatus.Waitlisted);
        }
    }

    /// <summary>
    /// Drops an enrolled learner, then gives the free seat to the earliest eligible
    /// learner on the waitlist. Waitlisted learners who fail the enrollment rule
    /// are removed from the waitlist.
    /// </summary>
    public DropResult Drop(string? learnerId)
    {
        if (string.IsNullOrWhiteSpace(learnerId))
        {
            return DropResult.Refused(DropStatus.InvalidRequest);
        }

        lock (_lock)
        {
            int index = _enrolled.FindIndex(l => l.Id == learnerId);
            if (index < 0)
            {
                return DropResult.Refused(DropStatus.NotEnrolled);
            }

            _enrolled.RemoveAt(index);

            string? promotedLearnerId = null;
            var removed = new List<string>();

            while (_waitlist.Count > 0)
            {
                Learner next = _waitlist.Dequeue();

                if (EligibilityRules.MeetsEnrollmentRule(next))
                {
                    _enrolled.Add(next);
                    promotedLearnerId = next.Id;
                    break;
                }

                removed.Add(next.Id);
            }

            return new DropResult(DropStatus.Dropped, promotedLearnerId, removed);
        }
    }

    private bool IsEnrolled(string learnerId) => _enrolled.Any(l => l.Id == learnerId);

    private bool IsWaitlisted(string learnerId) => _waitlist.Any(l => l.Id == learnerId);
}