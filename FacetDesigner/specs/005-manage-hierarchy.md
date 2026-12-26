# Spec 005: Hierarchy tab

**Status:** Approved (2026-12-24), changed 2026-12-25
**Date:** 2026-12-24

Shared rules and markers are in the [overview](README.md).

## Problem

Some Facets are organised in levels. Processes, for example, might have areas, groups and processes. A designer needs to define those levels.

## Scope

**In:** listing, creating, editing and deleting the hierarchy levels of a Facet that has Hierarchy on.

**Out:** placing actual objects in the hierarchy.

## Domain Model

| Grid column | Type | Rules |
|---|---|---|
| ID | Guid | Permanent, assigned by the system |
| Level | Number | 1 is the highest |
| Name | Translated text | Required, reading "(!)" in the mock as "required" **[Proposed]**. Unique within the Facet in English **[Proposed]** |
| Description | Translated text | Required, at most 1,000 characters, for the same reason **[Proposed]** |
| Icon/Color | Icon selector | Optional **[Proposed]** |

**[Proposed]** Levels are always 1, 2, 3... with no gaps. A new level is added at the bottom. Its position can be changed in the Edit popup, and the other levels are renumbered. Deleting a level renumbers the ones below it.

## Acceptance Criteria

- **AC-1** Given two levels, when I create another, then it is level 3.
- **AC-2** Given levels A, B and C, when I change C to level 1, then the order is C, A, B.
- **AC-3** Given levels A, B and C, when I delete A and confirm, then B is level 1 and C is level 2, with unchanged IDs.
- **AC-4** Given the popup, when I leave Name or Description empty in English, then I get an error.
- **AC-5** Given a level "Area", when I add "area" to the same Facet, then I get a duplicate name error.
- **AC-6** Given the popup, when I pick an icon and a color, then the grid shows the icon in that color.
