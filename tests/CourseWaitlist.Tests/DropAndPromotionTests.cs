using Xunit;

namespace CourseWaitlist.Tests;

public class DropAndPromotionTests
{
    // --- Drop opens a seat ---

    [Fact]
    public void Dropping_an_enrolled_learner_frees_the_seat()
    {
        var service = new CourseRegistrationService(capacity: 1);
        service.Enroll(TestLearners.Eligible("A"));

        var result = service.Drop("A");

        Assert.Equal(DropStatus.Dropped, result.Status);
        Assert.Null(result.PromotedLearnerId);
        Assert.Empty(result.RemovedFromWaitlist);
        Assert.Empty(service.EnrolledLearnerIds);
    }

    [Fact]
    public void A_dropped_learner_can_enroll_again()
    {
        var service = new CourseRegistrationService(capacity: 1);
        service.Enroll(TestLearners.Eligible("A"));
        service.Drop("A");

        var result = service.Enroll(TestLearners.Eligible("A"));

        Assert.Equal(EnrollStatus.Enrolled, result.Status);
    }

    // --- FIFO promotion ---

    [Fact]
    public void Drop_promotes_the_earliest_waitlisted_learner()
    {
        var service = new CourseRegistrationService(capacity: 1);
        service.Enroll(TestLearners.Eligible("A"));
        service.Enroll(TestLearners.Eligible("B"));
        service.Enroll(TestLearners.Eligible("C"));

        var result = service.Drop("A");

        Assert.Equal(DropStatus.Dropped, result.Status);
        Assert.Equal("B", result.PromotedLearnerId);
        Assert.Equal(new[] { "B" }, service.EnrolledLearnerIds);
        Assert.Equal(new[] { "C" }, service.WaitlistLearnerIds);
    }

    [Fact]
    public void Promotions_follow_arrival_order_across_several_drops()
    {
        var service = new CourseRegistrationService(capacity: 1);
        service.Enroll(TestLearners.Eligible("A"));
        service.Enroll(TestLearners.Eligible("B"));
        service.Enroll(TestLearners.Eligible("C"));
        service.Enroll(TestLearners.Eligible("D"));

        var first = service.Drop("A");
        var second = service.Drop("B");
        var third = service.Drop("C");

        Assert.Equal("B", first.PromotedLearnerId);
        Assert.Equal("C", second.PromotedLearnerId);
        Assert.Equal("D", third.PromotedLearnerId);
    }

    [Fact]
    public void Promotion_never_pushes_enrollment_above_capacity()
    {
        var service = new CourseRegistrationService(capacity: 2);
        service.Enroll(TestLearners.Eligible("A"));
        service.Enroll(TestLearners.Eligible("B"));
        service.Enroll(TestLearners.Eligible("C"));
        service.Enroll(TestLearners.Eligible("D"));

        service.Drop("A");

        Assert.Equal(2, service.EnrolledLearnerIds.Count);
        Assert.Equal(new[] { "B", "C" }, service.EnrolledLearnerIds);
        Assert.Equal(new[] { "D" }, service.WaitlistLearnerIds);
    }

    // --- Ineligible learners at the front are skipped and removed ---

    [Fact]
    public void Ineligible_learner_at_the_front_is_removed_and_the_next_learner_is_promoted()
    {
        var service = new CourseRegistrationService(capacity: 1);
        service.Enroll(TestLearners.Eligible("A"));
        service.Enroll(TestLearners.LowScore("B"));
        service.Enroll(TestLearners.Eligible("C"));

        var result = service.Drop("A");

        Assert.Equal("C", result.PromotedLearnerId);
        Assert.Equal(new[] { "B" }, result.RemovedFromWaitlist);
        Assert.Equal(new[] { "C" }, service.EnrolledLearnerIds);
        Assert.Empty(service.WaitlistLearnerIds);
    }

    [Fact]
    public void All_ineligible_learners_are_removed_when_nobody_can_be_promoted()
    {
        var service = new CourseRegistrationService(capacity: 1);
        service.Enroll(TestLearners.Eligible("A"));
        service.Enroll(TestLearners.LowScore("B"));
        service.Enroll(TestLearners.LowScore("C"));

        var result = service.Drop("A");

        Assert.Equal(DropStatus.Dropped, result.Status);
        Assert.Null(result.PromotedLearnerId);
        Assert.Equal(new[] { "B", "C" }, result.RemovedFromWaitlist);
        Assert.Empty(service.EnrolledLearnerIds);
        Assert.Empty(service.WaitlistLearnerIds);
    }

    [Fact]
    public void Ineligible_learner_behind_the_front_is_only_removed_when_it_reaches_the_front()
    {
        var service = new CourseRegistrationService(capacity: 1);
        service.Enroll(TestLearners.Eligible("A"));
        service.Enroll(TestLearners.Eligible("B"));
        service.Enroll(TestLearners.LowScore("C"));
        service.Enroll(TestLearners.Eligible("D"));

        var first = service.Drop("A");

        Assert.Equal("B", first.PromotedLearnerId);
        Assert.Empty(first.RemovedFromWaitlist);
        Assert.Equal(new[] { "C", "D" }, service.WaitlistLearnerIds);

        var second = service.Drop("B");

        Assert.Equal("D", second.PromotedLearnerId);
        Assert.Equal(new[] { "C" }, second.RemovedFromWaitlist);
        Assert.Empty(service.WaitlistLearnerIds);
    }

    [Fact]
    public void A_removed_learner_is_neither_enrolled_nor_waitlisted_and_can_apply_again()
    {
        var service = new CourseRegistrationService(capacity: 1);
        service.Enroll(TestLearners.Eligible("A"));
        service.Enroll(TestLearners.LowScore("B"));
        service.Drop("A");

        Assert.DoesNotContain("B", service.EnrolledLearnerIds);
        Assert.DoesNotContain("B", service.WaitlistLearnerIds);

        // The seat is free, so B is judged against the enrollment rule and refused.
        var result = service.Enroll(TestLearners.LowScore("B"));
        Assert.Equal(EnrollStatus.NotEligible, result.Status);
    }

    // --- Invalid and repeated drops ---

    [Fact]
    public void Dropping_an_unknown_learner_changes_nothing()
    {
        var service = new CourseRegistrationService(capacity: 1);
        service.Enroll(TestLearners.Eligible("A"));
        service.Enroll(TestLearners.Eligible("B"));

        var result = service.Drop("X");

        Assert.Equal(DropStatus.NotEnrolled, result.Status);
        Assert.Equal(new[] { "A" }, service.EnrolledLearnerIds);
        Assert.Equal(new[] { "B" }, service.WaitlistLearnerIds);
    }

    [Fact]
    public void Dropping_a_waitlisted_learner_changes_nothing()
    {
        var service = new CourseRegistrationService(capacity: 1);
        service.Enroll(TestLearners.Eligible("A"));
        service.Enroll(TestLearners.Eligible("B"));

        var result = service.Drop("B");

        Assert.Equal(DropStatus.NotEnrolled, result.Status);
        Assert.Equal(new[] { "A" }, service.EnrolledLearnerIds);
        Assert.Equal(new[] { "B" }, service.WaitlistLearnerIds);
    }

    [Fact]
    public void Repeated_drop_returns_not_enrolled_and_does_not_promote_again()
    {
        var service = new CourseRegistrationService(capacity: 1);
        service.Enroll(TestLearners.Eligible("A"));
        service.Enroll(TestLearners.Eligible("B"));
        service.Enroll(TestLearners.Eligible("C"));

        var first = service.Drop("A");
        var second = service.Drop("A");

        Assert.Equal(DropStatus.Dropped, first.Status);
        Assert.Equal(DropStatus.NotEnrolled, second.Status);
        Assert.Null(second.PromotedLearnerId);
        Assert.Equal(new[] { "B" }, service.EnrolledLearnerIds);
        Assert.Equal(new[] { "C" }, service.WaitlistLearnerIds);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Refuses_a_drop_with_a_missing_or_blank_id(string? learnerId)
    {
        var service = new CourseRegistrationService(capacity: 1);
        service.Enroll(TestLearners.Eligible("A"));

        var result = service.Drop(learnerId);

        Assert.Equal(DropStatus.InvalidRequest, result.Status);
        Assert.Equal(new[] { "A" }, service.EnrolledLearnerIds);
    }
}