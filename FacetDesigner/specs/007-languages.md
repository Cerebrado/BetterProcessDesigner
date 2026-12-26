# Spec 007: Languages and translated text

**Status:** Approved (2026-12-24), changed 2026-12-26
**Date:** 2026-12-24

Shared rules and markers are in the [overview](README.md).

## Problem

Designers need to enter names and descriptions in several languages.

## Scope

**In:** the translated text controls used in popups and grids, and the list of languages in Settings.

**Out:** translating the Designer's own screens, and automatic translation.

## Behaviour

### Languages

- In the file a language is its Windows culture number, taken from its default region: 1033 for English, 3082 for Spanish, 1031 for German. Languages without such a number are not offered. **[Proposed]**
- Settings holds the languages of the design. English (`en`) is always there, comes first **[Proposed]** and can't be removed.
- There is no default language. "Required" means required in English, and lists are sorted by the English text.
- Removing a language deletes its texts, after a confirmation that says how many **[Proposed]**.

### In a popup

Each translated field is a fieldset titled Name or Description. It holds a table with one row for each language in Settings: the language, and a box for the text.

```text
+- Name -------------------------+
| Language    Text               |
| English *   [Systems         ] |
| Spanish     [Sistemas        ] |
| German      [                ] |
+--------------------------------+
```

### In a grid

The English text is followed by a link such as **(2/3)**: two of the three languages have a text. The link opens a popup with only that field's fieldset, where it can be edited and saved.

**[Proposed]**

- With only English in Settings, the link says (1/1).
- For System items the popup shows the texts, but they can't be changed.
- Missing translations are left out of the JSON.

### Where it applies

Names of Facets, groups, attributes, levels and shapes, and descriptions of attributes and levels.

The controls are in `BetterProcessDesigner.Common`, so another application can use them. They get the languages and texts as parameters and know nothing about Facets.

## Acceptance Criteria

- **AC-1** Given English and Spanish in Settings, when I open a popup with a name, then its fieldset has a row for each.
- **AC-2** Given a required field with only Spanish filled in, when I save, then I get an error that asks for English.
- **AC-3** Given a missing Spanish text, when I Save the design, then the JSON has no `3082` entry for it.
- **AC-4** Given English, then Settings has no Remove for it, and a request to remove it is refused.
- **AC-5** Given 12 Spanish texts, when I remove Spanish, then the confirmation says 12 texts will be deleted.
- **AC-6** Given three languages and a name in English only, then the grid shows (1/3) after it.
- **AC-7** Given that link, when I click it, enter the Spanish name and save, then the grid shows (2/3) and nothing else about the item changed.
- **AC-8** Given I change a translation and have not pressed Save, then no file has changed.
