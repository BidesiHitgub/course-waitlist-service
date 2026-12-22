using Xunit;

namespace CourseWaitlist.Tests;

public class EnrollTests
{
    // --- Capacity available ---

    [Fact]
    public void Enrolls_eligible_learner_when_a_seat_is_free()
    {
        var service = new CourseRegistrationService(capacity: 2);

        var result = service.Enroll(TestLearners.Eligible("A"));

        Assert.Equal(EnrollStatus.Enrolled, result.Status);
        Assert.Equal(new[] { "A" }, service.EnrolledLearnerIds);
        Assert.Empty(service.WaitlistLearnerIds);
    }

    [Fact]
    public void Enrolls_learners_until_capacity_is_reached()
    {
        var service = new CourseRegistrationService(capacity: 2);

        var first = service.Enroll(TestLearners.Eligible("A"));
        var second = service.Enroll(TestLearners.Eligible("B"));

        Assert.Equal(EnrollStatus.Enrolled, first.Status);
        Assert.Equal(EnrollStatus.Enrolled, second.Status);
        Assert.Equal(new[] { "A", "B" }, service.EnrolledLearnerIds);
    }

    // --- Full capacity ---

    [Fact]
    public void Adds_eligible_learner_to_waitlist_when_course_is_full()
    {
        var service = new CourseRegistrationService(capacity: 1);
        service.Enroll(TestLearners.Eligible("A"));

        var result = service.Enroll(TestLearners.Eligible("B"));

        Assert.Equal(EnrollStatus.Waitlisted, result.Status);
        Assert.Equal(new[] { "A" }, service.EnrolledLearnerIds);
        Assert.Equal(new[] { "B" }, service.WaitlistLearnerIds);
    }

    [Fact]
    public void Waitlist_keeps_arrival_order()
    {
        var service = new CourseRegistrationService(capacity: 1);
        service.Enroll(TestLearners.Eligible("A"));

        service.Enroll(TestLearners.Eligible("B"));
        service.Enroll(TestLearners.Eligible("C"));
        service.Enroll(TestLearners.Eligible("D"));

        Assert.Equal(new[] { "B", "C", "D" }, service.WaitlistLearnerIds);
    }

    [Fact]
    public void Never_enrolls_more_learners_than_capacity()
    {
        var service = new CourseRegistrationService(capacity: 2);

        for (int i = 1; i <= 5; i++)
        {
            service.Enroll(TestLearners.Eligible($"L{i}"));
        }

        Assert.Equal(2, service.EnrolledLearnerIds.Count);
        Assert.Equal(3, service.WaitlistLearnerIds.Count);
    }

    // --- Duplicate requests ---

    [Fact]
    public void Repeated_enroll_for_an_enrolled_learner_creates_no_duplicate()
    {
        var service = new CourseRegistrationService(capacity: 2);
        service.Enroll(TestLearners.Eligible("A"));

        var result = service.Enroll(TestLearners.Eligible("A"));

        Assert.Equal(EnrollStatus.AlreadyEnrolled, result.Status);
        Assert.Equal(new[] { "A" }, service.EnrolledLearnerIds);
        Assert.Empty(service.WaitlistLearnerIds);
    }

    [Fact]
    public void Repeated_enroll_for_a_waitlisted_learner_creates_no_duplicate()
    {
        var service = new CourseRegistrationService(capacity: 1);
        service.Enroll(TestLearners.Eligible("A"));
        service.Enroll(TestLearners.Eligible("B"));

        var result = service.Enroll(TestLearners.Eligible("B"));

        Assert.Equal(EnrollStatus.AlreadyWaitlisted, result.Status);
        Assert.Equal(new[] { "A" }, service.EnrolledLearnerIds);
        Assert.Equal(new[] { "B" }, service.WaitlistLearnerIds);
    }

    // --- Prerequisite (eligibility) failures ---

    [Fact]
    public void Refuses_learner_with_low_score_when_a_seat_is_free()
    {
        var service = new CourseRegistrationService(capacity: 2);

        var result = service.Enroll(TestLearners.LowScore("A"));

        Assert.Equal(EnrollStatus.NotEligible, result.Status);
        Assert.Empty(service.EnrolledLearnerIds);
        Assert.Empty(service.WaitlistLearnerIds);
    }

    [Fact]
    public void Refuses_learner_with_no_score_when_a_seat_is_free()
    {
        var service = new CourseRegistrationService(capacity: 2);

        var result = service.Enroll(TestLearners.NoScore("A"));

        Assert.Equal(EnrollStatus.NotEligible, result.Status);
        Assert.Empty(service.EnrolledLearnerIds);
    }

    [Fact]
    public void Refuses_learner_who_is_not_an_immediate_joiner_when_a_seat_is_free()
    {
        var service = new CourseRegistrationService(capacity: 2);

        var result = service.Enroll(TestLearners.NotImmediateJoiner("A"));

        Assert.Equal(EnrollStatus.NotEligible, result.Status);
        Assert.Empty(service.EnrolledLearnerIds);
    }

    [Fact]
    public void Refuses_learner_who_is_not_an_immediate_joiner_when_course_is_full()
    {
        var service = new CourseRegistrationService(capacity: 1);
        service.Enroll(TestLearners.Eligible("A"));

        var result = service.Enroll(TestLearners.NotImmediateJoiner("B"));

        Assert.Equal(EnrollStatus.NotEligible, result.Status);
        Assert.Equal(new[] { "A" }, service.EnrolledLearnerIds);
        Assert.Empty(service.WaitlistLearnerIds);
    }

    [Fact]
    public void Immediate_joiner_with_low_score_may_join_the_waitlist_when_course_is_full()
    {
        // The waitlist rule only needs IsImmediateJoiner. The score is checked at promotion.
        var service = new CourseRegistrationService(capacity: 1);
        service.Enroll(TestLearners.Eligible("A"));

        var result = service.Enroll(TestLearners.LowScore("B"));

        Assert.Equal(EnrollStatus.Waitlisted, result.Status);
        Assert.Equal(new[] { "B" }, service.WaitlistLearnerIds);
    }

    // --- Invalid requests ---

    [Fact]
    public void Refuses_a_null_learner()
    {
        var service = new CourseRegistrationService(capacity: 1);

        var result = service.Enroll(null);

        Assert.Equal(EnrollStatus.InvalidRequest, result.Status);
        Assert.Empty(service.EnrolledLearnerIds);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Refuses_a_learner_with_a_blank_id(string id)
    {
        var service = new CourseRegistrationService(capacity: 1);

        var result = service.Enroll(TestLearners.Eligible(id));

        Assert.Equal(EnrollStatus.InvalidRequest, result.Status);
        Assert.Empty(service.EnrolledLearnerIds);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Refuses_a_capacity_below_one(int capacity)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new CourseRegistrationService(capacity));
    }
}