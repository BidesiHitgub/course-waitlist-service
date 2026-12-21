# AI Prompt and Use Record

This file records how AI was used on this project: what was asked, what the AI
answered, whether each suggestion was accepted, edited, or rejected, which files or
decisions it informed, and how the result was verified.

Notes:
- Prompts were written in Hinglish (Hindi in English letters). They are summarized
  here in English.
- No credentials, secrets, or real personal data were put in any prompt. Learner
  names in examples are fictional.
- "Pending" in the Verification column means the check is planned but the tests do
  not exist yet. It is updated when they do.

## Design phase

| # | Activity | Prompt (summary) | AI response (summary) | Decision | Files / decisions informed | Verification |
|---|---|---|---|---|---|---|
| 1 | Understand the assignment | Explain the assessment PDF section by section in simple words. | Summarized the objective, acceptance criteria, scope limits, and deliverables. | Accepted | Overall plan; list of deliverables | Asked where in the PDF each point appears (for example, whether join-time eligibility is required) and checked the answers against the PDF text. |
| 2 | Waitlist policy for an ineligible learner | Explain "skip" versus "retain" with an example. | Described two options: keep the skipped learner in the queue, or remove them. First recommended keeping, then recommended removing after I pointed out that eligibility would never change. | Edited: chose removal, based on how interview shortlists work (a rejected candidate is not kept in the queue). | `docs/DESIGN.md` Assumption 7 and Section 7 | Pending: test where the front learner is ineligible, is removed, and the next learner is promoted. |
| 3 | Voluntary exit from the waitlist | Asked whether a waiting learner should be able to leave the waitlist. | Suggested adding it, then withdrew the suggestion when I asked if the PDF requires it. | Rejected: not required by the PDF and outside the scope boundaries. | `docs/DESIGN.md` Assumption 8; the README limitations section will note it | PDF acceptance criteria 3 and 5 only cover dropping an enrolled learner. A drop by a waitlisted learner returns `NotEnrolled` (test pending). |
| 4 | Making "ineligible at the front" reachable | Asked how an ineligible learner can reach the front if eligibility is checked when joining. | Suggested letting a learner's score change while waiting, so the check at promotion could fail. | Rejected: I replaced it with a different rule (joining needs `IsImmediateJoiner`; promotion also needs a percentage above 70), so learner data stays unchanged. | `docs/DESIGN.md` Assumptions 2 to 4, Sections 4, 5, and 7 | Pending: test with a learner who joins with 60% and is removed at promotion. |
| 5 | Draft the design document | Draft the design specification section by section. | Produced an outline and text for each section. | Edited: I changed the eligibility rules (decision 4), kept one `NotEligible` result for both refusals, and rejected the mutable-score wording. | `docs/DESIGN.md` | Read the final text against the PDF's required design contents (boundary, data model, invariants, promotion rule, concurrency, assumptions, tradeoffs). |