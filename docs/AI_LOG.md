# AI Prompt and Use Record

This file records how AI was used on this project: what was asked, what the AI
answered, whether each suggestion was accepted, edited, or rejected, which files or
decisions it informed, and how the result was verified.

Notes:
- Prompts were written in Hinglish (Hindi in English letters). They are summarized
  here in English.
- No credentials, secrets, or real personal data were put in any prompt. Learner
  names in examples are fictional.
- "Pending" in the Verification column means the check is planned but has not been
  done yet.

## Design phase

| # | Activity | Prompt (summary) | AI response (summary) | Decision | Files / decisions informed | Verification |
|---|---|---|---|---|---|---|
| 1 | Understand the assignment | Explain the assessment PDF section by section in simple words. | Summarized the objective, acceptance criteria, scope limits, and deliverables. | Accepted | Overall plan; list of deliverables | Asked where in the PDF each point appears (for example, whether join-time eligibility is required) and checked the answers against the PDF text. |
| 2 | Waitlist policy for an ineligible learner | Explain "skip" versus "retain" with an example. | Described two options: keep the skipped learner in the queue, or remove them. First recommended keeping, then recommended removing after I pointed out that eligibility would never change. | Edited: chose removal, based on how interview shortlists work (a rejected candidate is not kept in the queue). | `docs/DESIGN.md` Assumption 7 and Section 7 | Tests `Ineligible_learner_at_the_front_is_removed_and_the_next_learner_is_promoted`, `All_ineligible_learners_are_removed_when_nobody_can_be_promoted`, and `Ineligible_learner_behind_the_front_is_only_removed_when_it_reaches_the_front` pass. |
| 3 | Voluntary exit from the waitlist | Asked whether a waiting learner should be able to leave the waitlist. | Suggested adding it, then withdrew the suggestion when I asked if the PDF requires it. | Rejected: not required by the PDF and outside the scope boundaries. | `docs/DESIGN.md` Assumption 8; README limitations | PDF acceptance criteria 3 and 5 only cover dropping an enrolled learner. Test `Dropping_a_waitlisted_learner_changes_nothing` passes. |
| 4 | Making "ineligible at the front" reachable | Asked how an ineligible learner can reach the front if eligibility is checked when joining. | Suggested letting a learner's score change while waiting, so the check at promotion could fail. | Rejected: I replaced it with a different rule (joining needs `IsImmediateJoiner`; promotion also needs a percentage above 70), so learner data stays unchanged. | `docs/DESIGN.md` Assumptions 2 to 4, Sections 4, 5, and 7 | Test `Immediate_joiner_with_low_score_may_join_the_waitlist_when_course_is_full` and the removal tests listed in entry 2 pass. |
| 5 | Draft the design document | Draft the design specification section by section. | Produced an outline and text for each section. | Edited: I changed the eligibility rules (decision 4), kept one `NotEligible` result for both refusals, and rejected the mutable-score wording. | `docs/DESIGN.md` | Read the final text against the PDF's required design contents (boundary, data model, invariants, promotion rule, concurrency, assumptions, tradeoffs). |

## Implementation phase

| # | Activity | Prompt (summary) | AI response (summary) | Decision | Files / decisions informed | Verification |
|---|---|---|---|---|---|---|
| 6 | Domain types and eligibility rules | Write the learner type, the result types, and the two eligibility rules from the design document. | Produced `Learner` as an immutable record, status enums and result records, and `EligibilityRules` with the enrollment rule and the waitlist rule. | Accepted as given. | `src/CourseWaitlist/Learner.cs`, `Results.cs`, `EligibilityRules.cs` | Build succeeds. `EligibilityRulesTests` pass. Mutation check: changed `>` to `>=` in the enrollment rule, and `Enrollment_rule_needs_a_percentage_greater_than_70` failed for 70 (expected False, actual True). Reverted, and all tests passed again. |
| 7 | Service logic | Write the service with enroll, drop, FIFO promotion, and a lock, following the design document. | Produced `CourseRegistrationService` with one lock, a list for enrolled learners, a queue for the waitlist, the check order from Design Section 5, and a promotion loop that removes ineligible learners. | Accepted as given. | `src/CourseWaitlist/CourseRegistrationService.cs` | Compared the order of checks in `Enroll` with the table in Design Section 5. Mutation check: replaced `lock (_lock)` in `Enroll` with `if (true)`, and two concurrency tests failed (for example, the duplicate-request test expected 1 record but found 3). Restored the lock, and all tests passed again. |
| 8 | Automated tests | Write focused tests for available capacity, full capacity, duplicate requests, FIFO promotion, prerequisite failure, invalid and repeated drops, and concurrency. | Produced five test files with 47 tests in total, using fictional learners. | Accepted as given. | `tests/CourseWaitlist.Tests/*` | `dotnet test` passes with 47 tests. The two mutation checks in entries 6 and 7 show the boundary test and the concurrency tests can fail. Only these two faults were tried, so this is not complete coverage. |
| 9 | README | Write a brief README with setup, test commands, and a limitations section. | Produced the README, including limitations such as in-memory data and a best-effort concurrency test. | Edited: I supplied the exact SDK version (11.0.101). | `README.md` | Pending: clone the repository fresh and run `dotnet build` and `dotnet test` using only the README. |