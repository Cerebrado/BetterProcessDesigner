# Spec 003: Attributes tab

**Status:** Approved (2026-12-24), changed 2026-12-26
**Date:** 2026-12-24

Shared rules and markers are in the [overview](README.md).

## Problem

A designer needs to decide what information each Facet holds and how Facets relate, for example that a Process uses a list of Applications.

## Scope

**In:** listing, creating, editing and deleting the attributes of the selected Facet.

The tab lists the Facet's groups on the left, by name, and the attributes of the selected group on the right. The first group is selected when the tab opens. **New** above the attributes adds one to the selected group.

**Out:** cascading Facet selection ("2.0" in the notes), the types listed as "To Consider", and entering or validating values.

## Domain Model

| Grid column | Type | Rules |
|---|---|---|
| ID | Guid | Permanent, assigned by the system |
| Group | Choice, or type a new one | Required. One of this Facet's groups; changing it moves the attribute. Not a grid column. See 002 |
| SysName | Text | Required. It can be changed in the Edit popup, except on System items. The name the program shows and uses. Unique within the Facet |
| Name | Translated text | Optional in every language. See 007 |
| Description | Translated text | Optional, at most 1,000 characters **[Proposed]**. The grid shows the first translation in the order of the languages |
| DataType | Choice | One of the types below. The screens show its label, the JSON its name |
| Source | Depends on DataType | See below |
| MultiCulture | Yes/No | Only for SingleLineText, MultiLineText and Html. The popup hides it for other types. Replaces `LanguageIndependent` in the notes, with the opposite meaning |
| Readonly | Yes/No | Called `UpdateDisabled` in the notes |
| Searchable | Yes/No | |
| System | Yes/No | Yes for attributes that come with the Designer. Only in the JSON: the screens never show it, and users can't set it |

The grid shows a green check for Yes and a black X for No. The headers of MultiCulture, Readonly and Searchable are the icons Translate, Lock and Search, with the name on hover. The popup shows the same icons beside its switches.

MultiCulture, Readonly and Searchable are written to the JSON without further meaning in the Designer. They default to No **[Proposed]**.

### Types

| Kind | Types | Source |
|---|---|---|
| String | SingleLineText, MultiLineText, Html, Email, Link, Color, Password | None |
| Other simple | Boolean, Integer, Decimal, DateTime, Date, Time | None |
| Value selection | SingleSelectionValue, MultiSelectionValues | A list of values |
| Value tree | CascadingValues | A tree of values |
| Facet selection | SingleSelectionEntity, MultiSelectionEntity | A Facet, which may be the same one |
| Files | DocumentsAndImages **[Proposed]** name, because the notes are cut off | None |

`Id` is in the notes' type list, but **[Proposed]** designers can't choose it, because every object needs one anyway.

### Labels

Single line text, Multi-line text, HTML, Email, Link, Color, Password, Yes/No, Whole number, Decimal number, Date and time, Date, Time, Single choice, Multiple choice, Cascading choice, Single Facet item, Multiple Facet items, Documents and images, in the order of the types above. **[Proposed]**

### System attributes

System attributes can be translated, but not edited or deleted, and their Actions cell is empty. Nothing on the screen says that they are System attributes. `InitialDesign.json` says which ones a design starts with.

**[Proposed]** Rules:

- Source values are plain text, not translated, and unique within their list or branch. At least one is needed.
- Any field can be changed at any time, including the type. Changing the type clears a Source or MultiCulture setting that no longer applies.
- Attributes are listed by SysName.
- After saving the popup, the attribute's group is selected.

## Acceptance Criteria

- **AC-1** Given a selected Facet, when I create an attribute, then it appears in the grid with a new ID.
- **AC-2** Given an attribute "Purpose", when I add "purpose" to the same Facet, then I get a duplicate SysName error.
- **AC-3** Given "Purpose" on Processes, when I add "Purpose" to Applications, then it succeeds.
- **AC-4** Given the popup, when I choose a value selection type, then Source lets me edit a list of values.
- **AC-5** Given the popup, when I choose a Facet selection type, then Source lets me choose a Facet.
- **AC-6** Given the popup, when I choose Integer, then Source and MultiCulture are not shown.
- **AC-7** Given a selection type with no Source, when I save, then I get an error.
- **AC-8** Given a selection attribute, when I change its type to Integer, then its Source is removed and its ID is unchanged.
- **AC-9** Given an attribute, when I delete it and confirm, then it leaves the grid, and existing versions still contain it.
- **AC-10** Given I change an attribute and have not pressed Save, then no file has changed.
- **AC-11** Given the popup, when I choose Email, then MultiCulture is not shown, and an attribute that had it on loses it.
- **AC-12** Given a System attribute, then its Actions cell is empty, and any request to change it, other than its translations, is refused.
- **AC-13** Given an attribute, when I save it without a group, then I get an error.
- **AC-14** Given the grid and the popup, then each DataType shows its label.
- **AC-15** Given groups "Details" and "History", when I select "History", then only its attributes are listed.
- **AC-16** Given "History" is selected, when I press New, then the popup's group is "History".
