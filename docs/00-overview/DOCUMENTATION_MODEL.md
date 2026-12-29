# Documentation Model

## Document roles

1. **Requirements** define what the product must do and why.
2. **Test scenarios** express requirements as concrete input/output examples and provide repeatable verification.
3. **ADRs** explain accepted technical choices and their consequences.
4. **Module docs** describe what the inspected code currently does.
5. **Stage docs** record work packages and verification history.
6. **PROJECT_STATE.md** is the concise context-recovery snapshot.

## Stable identifiers

- Requirement: REQ-<AREA>-nnn, e.g. REQ-CIV-005.
- Decision: ADR-<AREA>-nnn, e.g. ADR-IMP-003.
- Stage: Stage_6.12.
- Test: S6.12-T01.
- Open issue: OPEN-<AREA>-nnn.

Never reuse an ID. Mark replaced content superseded and link to the replacement.

## Status vocabulary

Use statuses defined in AGENTS.md. A test's specification status is separate from execution result: a scenario may be specified but not yet run.

## Traceability

Each requirement links to test IDs, ADRs, and expected implementation files. Each test links to the requirement(s) it verifies. Record actual output separately from expected output.

## Scenario-driven design

A concrete example may expose an ambiguous requirement before implementation. Record it as Exploratory, list viable behaviors, obtain the owner's decision, then update the requirement and convert the accepted behavior into an Acceptance scenario. Never make an accidental current-code behavior normative.

## Updating documentation

A behavior-changing task may require coordinated changes to requirements, ADRs, module docs, Stage docs, scenarios, and Project State. Update only affected documents. Do not duplicate long explanations; link to the canonical document.
