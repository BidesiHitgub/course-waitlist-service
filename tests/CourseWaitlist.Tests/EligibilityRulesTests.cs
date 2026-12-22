using Xunit;

namespace CourseWaitlist.Tests;

public class EligibilityRulesTests
{
    // --- Enrollment rule: immediate joiner AND percentage greater than 70 ---

    [Theory]
    [InlineData(71.0, true)]
    [InlineData(70.01, true)]
    [InlineData(100.0, true)]
    [InlineData(70.0, false)]
    [InlineData(69.99, false)]
    [InlineData(0.0, false)]
    public void Enrollment_rule_needs_a_percentage_greater_than_70(double percentage, bool expected)
    {
        var learner = new Learner("A", Convert.ToDecimal(percentage), IsImmediateJoiner: true);

        Assert.Equal(expected, EligibilityRules.MeetsEnrollmentRule(learner));
    }

    [Fact]
    public void Enrollment_rule_fails_when_no_percentage_is_recorded()
    {
        var learner = new Learner("A", null, IsImmediateJoiner: true);

        Assert.False(EligibilityRules.MeetsEnrollmentRule(learner));
    }

    [Fact]
    public void Enrollment_rule_fails_for_a_learner_who_is_not_an_immediate_joiner()
    {
        var learner = new Learner("A", 95m, IsImmediateJoiner: false);

        Assert.False(EligibilityRules.MeetsEnrollmentRule(learner));
    }

    // --- Waitlist rule: immediate joiner only ---

    [Theory]
    [InlineData(95.0)]
    [InlineData(60.0)]
    public void Waitlist_rule_passes_for_an_immediate_joiner_whatever_the_percentage(double percentage)
    {
        var learner = new Learner("A", Convert.ToDecimal(percentage), IsImmediateJoiner: true);

        Assert.True(EligibilityRules.MeetsWaitlistRule(learner));
    }

    [Fact]
    public void Waitlist_rule_passes_for_an_immediate_joiner_with_no_percentage()
    {
        var learner = new Learner("A", null, IsImmediateJoiner: true);

        Assert.True(EligibilityRules.MeetsWaitlistRule(learner));
    }

    [Fact]
    public void Waitlist_rule_fails_for_a_learner_who_is_not_an_immediate_joiner()
    {
        var learner = new Learner("A", 95m, IsImmediateJoiner: false);

        Assert.False(EligibilityRules.MeetsWaitlistRule(learner));
    }
}