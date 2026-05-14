# Uklon Delivery Interview Task

This repository is a small interview exercise for a backend engineer.

The task is to **review an already prepared change set** live during the interview, as if this were a normal production code review discussion.

## Product context

The service tracks whether a driver can take delivery orders.

Assume this service is part of a real production system:

- it runs in a **multi-pod** environment
- it is hosted on **Kubernetes**
- changes are delivered through a **Canary release cycle**

When reviewing the change, consider not only the happy path, but also how the behavior may look under concurrent traffic, during partial rollout, and while different application versions may temporarily coexist.

If you are unsure about any production assumption, deployment detail, or runtime behavior, you are encouraged to **ask questions during the interview**. Treat the interviewer as the teammate who can provide missing context.

### Initial state

Originally, the system supported only a binary driver state:

- a driver either had no active order
- or had exactly one active order

A second order assignment for the same driver was rejected.

## Proposed feature

The business requirement changed:

- a driver may now take **multiple active orders**
- a driver may have up to **3 active orders at the same time**
- once a driver reaches that limit, any additional order assignment must be rejected
- when an active order is completed or released, the driver should be able to take another one again

## Candidate task

Review the changes in this repository and walk through your findings during the call.

Treat it as a real code review:

- identify bugs, edge cases, risky assumptions, and maintainability issues
- check whether the implementation fully matches the requirement
- pay attention to API behavior, configuration, persistence, migrations, and tests
- call out anything that could break in production or make future changes harder

The expected outcome is **a high-signal live review**, not a rewritten implementation.

The goal of the exercise is to evaluate engineering judgment, attention to detail, and review quality.
