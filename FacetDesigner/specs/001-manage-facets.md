# Spec 001: Main screen and Facets

**Status:** Approved (2026-12-24), changed 2026-12-26
**Date:** 2026-12-24

The screen layout, shared rules and markers are in the [overview](README.md).

## Problem

A designer needs to define the kinds of object their organisation works with, such as Processes and Applications, without a developer.

## Scope

**In:** the main screen, and creating, listing, selecting, editing and deleting Facets.

**Out:** the contents of each tab (003, 005, 006), Save (004), and what the three switches cause outside the Designer.

## Domain Model

| Field | Type | Rules |
|---|---|---|
| Id | Guid | Permanent, assigned by the system |
| SysName | Text | Required. It can be changed in the Edit popup, except on System items. The name the program shows and uses. Unique among Facets |
| Name | Translated text | Optional in every language. See 007 |
| Hierarchy | Yes/No | Default No **[Proposed]**. Shows the Hierarchy tab |
| Diagram | Yes/No | Default No **[Proposed]**. Shows the Shapes tab |
| Versionable | Yes/No | Default No **[Proposed]**. Called WF until 2026-12-26 |
| System | Yes/No | Yes for Facets that come with the Designer. Only in the JSON: the screens never show it, and users can't set it |

Rules:

- Hierarchy, Diagram and Versionable are switches in the grid, and a click changes them at once. The New and Edit popups have only the SysName and its translations.
- A design with no version starts with the contents of `InitialDesign.json` (004). Without that file it starts with no Facets.
- A switch that is on is green, also the disabled ones of a System Facet.
- A System Facet can be translated, but not switched, edited or deleted. Its Actions cell is empty and its switches are disabled. Nothing on the screen says that it is a System Facet.

**[Proposed]** Rules:

- Only the System item itself is protected. Users can still add their own attributes, levels and shapes to a System Facet, and change those.
- Hierarchy levels and shapes are never System items.
- Turning off Hierarchy or Diagram hides the tab and leaves its rows out of the JSON. The rows stay in memory and return if it is turned on again.
- Facets are listed by SysName. The first one is selected when the screen opens.
- A Facet cannot be deleted while an attribute of *another* Facet refers to it. Deleting a Facet deletes everything in its tabs.

## Edge Cases & Failure Modes

- With no Facets, the tabs area says to create one.
- After the selected Facet is deleted, the first remaining one is selected.

## Acceptance Criteria

- **AC-1** Given no Facet "Processes", when I create it in the popup, then it appears in the grid with a new ID and is selected.
- **AC-2** Given a Facet "Processes", when I create "processes", then the popup stays open with a duplicate name error.
- **AC-3** Given a Facet with Hierarchy and Diagram off, when I select it, then only the Attributes tab is shown.
- **AC-4** Given a selected Facet, when I turn on Diagram in the grid, then the Shapes tab appears without reloading.
- **AC-5** Given I am on the Shapes tab, when I select a Facet with Diagram off, then the Attributes tab is shown.
- **AC-6** Given a Facet with shapes, when I turn Diagram off and on again, then the shapes are still there.
- **AC-7** Given a Facet, when I translate its name, then its ID, SysName and all references to it are unchanged.
- **AC-8** Given a Facet, when I press Delete and cancel, then nothing changes.
- **AC-9** Given `Processes.Systems` refers to Applications, when I delete Applications, then it is refused and the message names `Processes.Systems`.
- **AC-10** Given two users have the design open, when one changes a Facet, then the other's screen is unchanged.
- **AC-11** Given no version and no `InitialDesign.json`, then there are no Facets.
- **AC-12** Given a System Facet, then its switches are disabled, its Actions cell is empty, and any request to change it, other than its translations, is refused.
- **AC-13** Given a System Facet, when I add an attribute to it, then I can edit and delete that attribute.
