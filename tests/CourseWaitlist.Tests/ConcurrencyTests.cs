using System.Collections.Concurrent;
using Xunit;

namespace CourseWaitlist.Tests;

public class ConcurrencyTests
{
    [Fact]
    public void Parallel_enrolls_never_exceed_capacity()
    {
        const int capacity = 10;
        const int requests = 100;
        var service = new CourseRegistrationService(capacity);
        var statuses = new ConcurrentBag<EnrollStatus>();

        Parallel.For(0, requests, i =>
        {
            statuses.Add(service.Enroll(TestLearners.Eligible($"L{i}")).Status);
        });

        var enrolled = service.EnrolledLearnerIds;
        var waitlisted = service.WaitlistLearnerIds;

        Assert.Equal(capacity, enrolled.Count);
        Assert.Equal(requests - capacity, waitlisted.Count);
        Assert.Equal(requests, enrolled.Concat(waitlisted).Distinct().Count());
        Assert.Equal(capacity, statuses.Count(s => s == EnrollStatus.Enrolled));
        Assert.Equal(requests - capacity, statuses.Count(s => s == EnrollStatus.Waitlisted));
    }

    [Fact]
    public void Parallel_duplicate_requests_for_one_learner_create_one_record()
    {
        const int requests = 50;
        var service = new CourseRegistrationService(capacity: 5);
        var statuses = new ConcurrentBag<EnrollStatus>();

        Parallel.For(0, requests, _ =>
        {
            statuses.Add(service.Enroll(TestLearners.Eligible("A")).Status);
        });

        Assert.Equal(new[] { "A" }, service.EnrolledLearnerIds);
        Assert.Empty(service.WaitlistLearnerIds);
        Assert.Equal(1, statuses.Count(s => s == EnrollStatus.Enrolled));
        Assert.Equal(requests - 1, statuses.Count(s => s == EnrollStatus.AlreadyEnrolled));
    }

    [Fact]
    public void Parallel_drops_promote_each_waitlisted_learner_once_in_arrival_order()
    {
        const int capacity = 5;
        const int waiting = 15;
        var service = new CourseRegistrationService(capacity);

        for (int i = 0; i < capacity; i++)
        {
            service.Enroll(TestLearners.Eligible($"E{i}"));
        }

        for (int i = 0; i < waiting; i++)
        {
            service.Enroll(TestLearners.Eligible($"W{i}"));
        }

        var promoted = new ConcurrentBag<string>();

        Parallel.For(0, capacity, i =>
        {
            var result = service.Drop($"E{i}");
            if (result.PromotedLearnerId is not null)
            {
                promoted.Add(result.PromotedLearnerId);
            }
        });

        var expectedEnrolled = Enumerable.Range(0, capacity).Select(i => $"W{i}").ToList();
        var expectedWaitlist = Enumerable.Range(capacity, waiting - capacity).Select(i => $"W{i}").ToList();

        Assert.Equal(capacity, promoted.Distinct().Count());
        Assert.Equal(expectedEnrolled, service.EnrolledLearnerIds.OrderBy(id => int.Parse(id[1..])).ToList());
        Assert.Equal(expectedWaitlist, service.WaitlistLearnerIds);
    }
}