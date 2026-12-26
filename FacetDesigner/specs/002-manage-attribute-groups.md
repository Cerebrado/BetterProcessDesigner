# Spec 002: Attribute groups

**Status:** Approved (2026-12-24), changed 2026-12-26
**Date:** 2026-12-24

Shared rules and markers are in the [overview](README.md).

## Problem

A Facet can have many attributes. Groups keep related ones together, such as "General" or "Compliance".

## Scope

**In:** adding, editing and deleting the groups of a Facet in the Attributes tab (003), and choosing or adding a group in the Attribute popup.

**Out:** how other applications display groups, and sharing a group between Facets.

## Domain Model

| Field | Type | Rules |
|---|---|---|
| Id | Guid | Permanent, assigned by the system |
| SysName | Text | Required. It can be changed in the Edit popup, except on System items. The name the program shows and uses. Unique within the Facet |
| Name | Translated text | Optional in every language. See 007 |
| System | Yes/No | Yes for groups that come with the Designer. They can be translated, but not edited or deleted |

A group belongs to one Facet, and every attribute belongs to one group of its Facet. Two Facets can each have a group with the same name.

Deleting a group also deletes its attributes. The confirmation says how many. A group that holds a System attribute cannot be deleted. **[Proposed]**

Wherever a group SysName is typed (the Attribute popup, and New and Edit of a group), an icon appears next to the field while the Facet has no group with that name, to say that it is new.

## Acceptance Criteria

- **AC-1** Given the Attribute popup, when I type a group name that doesn't exist and save, then the group is created in this Facet and assigned.
- **AC-2** Given a group "General", when I type "general" in the popup, then the existing group is used.
- **AC-3** Given the Attribute popup, when I type a new group and cancel, then no group is created.
- **AC-4** Given "General" on two Facets, when I translate one, then the other keeps its name.
- **AC-5** Given a group with 2 attributes, when I press Delete, then the confirmation says 2 attributes will be deleted, and confirming deletes the group and both.
- **AC-6** Given the Attributes tab, when I press New group, enter a SysName and save, then the group is in the list and selected.
- **AC-7** Given a group "General", when I type "Gener", then the new-name icon is shown, and when I complete it to "general", then it disappears.
- **AC-8** Given a group "General", when I add "general" to the same Facet, then I get a duplicate SysName error.
- **AC-9** Given a group with a System attribute, when I delete it, then it is refused.
- **AC-10** Given a System group, then it can be translated, its actions are not shown, and editing or deleting it is refused.
