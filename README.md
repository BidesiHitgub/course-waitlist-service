# Course Waitlist Service

A small C# service that manages enrollment for **one course offering**: enroll, drop,
and first in, first out (FIFO) waitlist promotion. Data is kept in memory. There is no
frontend, database, or authentication.

## Rules in short

- **Enrollment rule:** a learner can be enrolled only if `IsImmediateJoiner` is true
  **and** `ItSkillPercentage` is greater than 70. Exactly 70, or no score, does not qualify.
- **Waitlist rule:** when the course is full, a learner can join the waitlist if
  `IsImmediateJoiner` is true.
- **Promotion:** when an enrolled learner drops, the earliest learner on the waitlist
  who meets the enrollment rule gets the seat. Learners at the front who do not meet it
  are skipped and removed from the waitlist.
- A learner is enrolled or waitlisted at most once. Repeated requests and repeated
  drops return a clear result and change nothing.

The full specification, assumptions, and tradeoffs are in [docs/DESIGN.md](docs/DESIGN.md).

## Project layout

```
src/CourseWaitlist          the service (class library)
tests/CourseWaitlist.Tests  xUnit tests
docs/DESIGN.md              design specification
docs/AI_LOG.md              AI prompt and use record
CourseWaitlist.slnx         solution file
```

## Requirements

The .NET 11 SDK (developed and tested with 11.0.101). Nothing else needs to be installed.

## Build and test

Run these from the repository root:

```
dotnet build
dotnet test
```

## Example

```csharp
var service = new CourseRegistrationService(capacity: 1);

service.Enroll(new Learner("A", 85m, IsImmediateJoiner: true));   // Enrolled
service.Enroll(new Learner("B", 90m, IsImmediateJoiner: true));   // Waitlisted
service.Enroll(new Learner("B", 90m, IsImmediateJoiner: true));   // AlreadyWaitlisted

var result = service.Drop("A");   // Dropped, and B is promoted
// result.PromotedLearnerId == "B"
```

## Limitations and follow-up risks

- **In-memory only.** Data is lost when the program stops. A real version needs a
  database and a transaction or row lock in place of the in-process lock.
- **One process only.** The lock works inside one process. Several instances of the
  service would not coordinate.
- **Concurrency test is best effort.** It sends many parallel requests and checks the
  result, but a passing test cannot prove that a race condition is impossible.
- **No leaving the waitlist.** A waiting learner cannot withdraw. A drop request for a
  waitlisted learner returns `NotEnrolled`.
- **Learner data is trusted.** Only a blank id is rejected. Ids are compared exactly
  (case-sensitive, no trimming), and percentages are not range-checked.
- **Waitlist rule is lighter than the enrollment rule.** A learner below 70% can join the
  waitlist when the course is full but would be refused if a seat were free. They are
  removed at promotion. This is a deliberate tradeoff, described in the design document.
- **No limit on waitlist length.**
- **One course offering only.** Multiple offerings, terms, a catalog, and any API or
  user interface are out of scope.