# Design Specification: Course Waitlist Service

## 1. Overview

A small service that manages enrollment for **one course offering**. It supports
three operations: enroll, drop, and FIFO waitlist promotion. Data is held in memory.
There is no frontend, database, or authentication.

## 2. Assumptions

1. There is one course offering with a fixed capacity.
2. A learner has an `Id`, an `ItSkillPercentage` (which may be empty), and an
   `IsImmediateJoiner` flag (true or false).
3. **Enrollment rule (prerequisite):** a learner may be enrolled only if
   `IsImmediateJoiner` is true **and** `ItSkillPercentage` is **greater than 70**.
   A value of exactly 70 does not qualify. An empty percentage does not qualify.
4. **Waitlist rule:** a learner may join the waitlist only if `IsImmediateJoiner` is
   true. The percentage is not checked when joining.
5. A learner is in exactly one place: enrolled, on the waitlist, or neither.
   A repeated enroll request does not create a duplicate record.
6. The waitlist is first in, first out (FIFO).
7. **Ineligible policy:** when a seat opens, the learner at the front of the waitlist
   is checked against the enrollment rule. If they fail it, they are skipped and
   **removed from the waitlist**, and the next learner is considered. This repeats
   until someone is promoted or the waitlist is empty.
8. Only an enrolled learner can drop. A drop for a learner who is not enrolled
   (including one who is only waitlisted, or unknown) returns a clear result and
   changes nothing. Leaving the waitlist voluntarily is out of scope.
9. Data lives in memory and is lost when the program stops.
10. Operations on the course run one at a time under a lock, so concurrent requests
    cannot exceed capacity.
11. Out of scope: frontend, course catalog, payments, identity, multi-term
    registration, deployment, and a database.

## 3. Service Boundary

**In scope:** enroll, drop, and waitlist promotion for a single course offering.

**Interface:** a C# service class (`CourseRegistrationService`) that is called
directly from code and from the automated tests. There is no HTTP API and no UI.

**Out of scope:** everything listed in Assumption 11, and also leaving the waitlist
voluntarily.

## 4. Data Model

All data is held in memory inside the service.

| Item | Fields | Notes |
|---|---|---|
| Learner | `Id` (string), `ItSkillPercentage` (number, may be empty), `IsImmediateJoiner` (true or false) | Supplied with the enroll request and not changed afterwards. There is no separate learner store. |
| Course offering | `Id`, `Capacity` | Capacity is fixed when the service is created and must be at least 1. |
| Enrolled list | learners currently enrolled | Its size never exceeds `Capacity`. |
| Waitlist | learners waiting, in arrival order | A first in, first out queue. |

A learner's `Id` identifies them. Two requests with the same `Id` refer to the
same learner.

## 5. Operations and Results

Every operation returns a result describing what happened. A result other than
`Enrolled`, `Waitlisted`, or `Dropped` means the request was refused and no state
changed.

### Enroll(learner)

Checks run in this order:

| Order | Condition | Result |
|---|---|---|
| 1 | Learner is missing or `Id` is blank | `InvalidRequest` |
| 2 | Learner is already enrolled | `AlreadyEnrolled` |
| 3 | Learner is already on the waitlist | `AlreadyWaitlisted` |
| 4 | A seat is free and the learner meets the enrollment rule | `Enrolled` |
| 5 | A seat is free and the learner does not meet the enrollment rule | `NotEligible` |
| 6 | Course is full and the learner meets the waitlist rule | `Waitlisted` (added to the end of the queue) |
| 7 | Course is full and the learner does not meet the waitlist rule | `NotEligible` |

Duplicate checks run before the eligibility checks, so a repeated request always gets
the same answer as the first one.

### Drop(learnerId)

| Condition | Result |
|---|---|
| `learnerId` is missing or blank | `InvalidRequest` |
| Learner is not enrolled (unknown, only waitlisted, or already dropped) | `NotEnrolled` |
| Learner is enrolled | `Dropped`, then promotion runs (see Section 7) |

The `Dropped` result also reports which learner was promoted, if any, and which
learners were removed from the waitlist for failing the enrollment rule.

## 6. Invariants

These must hold after every operation, including refused ones:

1. The number of enrolled learners never exceeds `Capacity`.
2. A learner appears at most once across the enrolled list and the waitlist combined.
3. Every enrolled learner meets the enrollment rule, and every waitlisted learner
   meets the waitlist rule.
4. The waitlist keeps arrival order.
5. A refused request changes nothing.
6. If a seat is free, the waitlist is empty. A seat never stays empty while an eligible
   learner is waiting.

## 7. Waitlist Promotion Rule

Promotion runs after every successful drop, which frees one seat.

1. Take the learner at the front of the waitlist.
2. Check the enrollment rule for that learner.
3. If they meet it, enroll them. Promotion stops.
4. If they do not, remove them from the waitlist, report them in the result, and go
   back to step 1 with the next learner.
5. If the waitlist becomes empty, the seat stays free.

A waitlisted learner can fail the check because the waitlist rule is lighter than the
enrollment rule: joining needs only `IsImmediateJoiner`, while promotion also needs
a percentage above 70. An ineligible learner is never promoted and does not keep
their place in the queue.

## 8. Concurrency and Persistence

- **Persistence:** none. All data is in memory and is lost when the program stops.
- **Concurrency:** one lock inside the service guards every enroll and drop, including
  promotion. Only one operation changes the enrolled list or the waitlist at a time,
  so concurrent requests cannot exceed capacity or create duplicate records.
- **Testing:** a test sends many enroll requests in parallel for a course with few
  seats, then checks that the enrolled count equals the capacity and that no learner
  appears twice.

## 9. Tradeoffs

| Decision | Reason | Cost |
|---|---|---|
| In-memory data | The task allows it and nothing needs installing. | Data is lost on exit. |
| One lock for the whole service | Simple and obviously correct for one course. | No parallelism between operations. |
| Learner data sent with the enroll request | No separate learner store, which keeps scope small. | The caller is responsible for the learner data. |
| Lighter rule to join the waitlist, full rule to be promoted | Joining is a quick screen, and the full prerequisite is confirmed when a seat is actually offered. | A learner below 70% can join the waitlist when the course is full, but would have been refused if a seat were free. They are removed at promotion. |
| Remove ineligible learners from the waitlist | The queue stays accurate and nobody waits for a seat they cannot get. | A removed learner must join again at the back. |
| No voluntary leave from the waitlist | Not required by the task. | A waiting learner cannot withdraw. |