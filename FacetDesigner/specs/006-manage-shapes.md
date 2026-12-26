# Spec 006: Shapes tab

**Status:** Approved (2026-12-24), changed 2026-12-25
**Date:** 2026-12-24

Shared rules and markers are in the [overview](README.md).

## Problem

A Facet with diagrams needs a set of shapes to draw with, such as a start point, a user task or a gateway.

## Scope

**In:** listing, creating, editing and deleting the shapes of a Facet that has Diagram on.

**Out:** drawing diagrams, and rules about which shapes can connect.

## Domain Model

| Grid column | Type | Rules |
|---|---|---|
| ID | Guid | Permanent, assigned by the system |
| SysName | Text | Required. It can be changed in the Edit popup, except on System items. The name the program shows and uses. Unique within the Facet |
| Name | Translated text | Optional in every language. See 007 |
| Type | Choice | Required. One of the types below |
| SubType | Choice **[Proposed]** | Required only for types that have subtypes |
| Icon/Color | Icon selector | Optional **[Proposed]** |

| Type | Subtypes |
|---|---|
| Start, SubProcess, Event, End, Connector | None |
| Task | Task, User, Service, BusinessRule, Script |
| Gateway | And, Or, Xor |

**[Proposed]** changes from the notes: "br" is read as BusinessRule, "And Gateway (and, or, xor)" is named Gateway, and "Interface ??" is left out until it is decided. Shapes are listed by SysName.

## Acceptance Criteria

- **AC-1** Given a Facet with Diagram on, when I create a shape, then it appears in the grid with a new ID.
- **AC-2** Given the popup, when I choose Task, then SubType offers the five task subtypes.
- **AC-3** Given the popup with Task and User chosen, when I change Type to Start, then SubType is cleared and unavailable.
- **AC-4** Given Gateway without a SubType, when I save, then I get an error.
- **AC-5** Given a shape "Start", when I add "start" to the same Facet, then I get a duplicate SysName error.
- **AC-6** Given a shape, when I delete it and confirm, then it leaves the grid.
