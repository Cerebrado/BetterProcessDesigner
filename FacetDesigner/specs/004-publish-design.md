# Spec 004: Save a design version as JSON

**Status:** Approved (2026-12-24), changed 2026-12-26
**Date:** 2026-12-24

Shared rules and markers are in the [overview](README.md).

## Problem

A designer needs to work on changes safely, then release them together. The services that use the design need a complete, fixed file for each version.

## Scope

**In:** the Save button, the version on the main screen, and the JSON file.

**Out:** browsing or restoring old versions **[Proposed]**, and everything other services do with the file.

## Behaviour

**[Proposed]**

- Each user works on their own copy of the design, held in memory. Popups, switches and deletions change only that copy.
- **Save** writes the copy as a new design version, after a confirmation. Nothing else writes a file.
- Changes that were not saved are lost when the page is reloaded or closed, or the Designer stops. Before a reload or close, the browser asks for confirmation when there are such changes. It cannot warn when the Designer stops.
- Two users can work at once. Neither sees the other's changes, and each Save writes its own version, so the latest version holds only what its author had.
- A version is named by the moment it was saved, in UTC: `yyyy.MM.dd-HH.mm.ss.fff`. The top bar shows the name of the file the copy was read from or saved as last, with "Unsaved changes" when something would be lost.
- Save is disabled when the design is empty or has no unsaved changes.
- The file is `design-{Version}.json` in a configured folder. An existing version file is never changed or overwritten.
- **Save** and the **Draft** switch are in the top bar. With Draft on, the file is `design-{Version}-draft.json`, with the same content.
- A draft is replaced: when the file the copy came from, or saved last, is a draft, the next Save deletes it, whether it writes another draft or a final version.
- The latest version is loaded, draft or not. For a draft the switch starts on. Flipping the switch alone counts as a change, so a draft can be saved as final without other edits.

### Starting design

When a user opens the Designer it loads the latest version into memory. When there is no version, it loads `InitialDesign.json` from the same folder, which has the file format below (its `Version` is ignored). Without that file the design is empty.

### File format

```json
{
  "Version": "2026.12.26-15.30.00.000",
  "Cultures": [1033, 3082],
  "Facets": [
    {
      "Id": "0193f1c2-0000-7000-8000-000000000021",
      "SysName": "Processes",
      "Order": 1,
      "System": false,
      "Name": { "1033": "Processes", "3082": "Procesos" },
      "Hierarchy": true,
      "Diagram": true,
      "Versionable": true,
      "Hierarchies": [
        {
          "Id": "0193f1c2-0000-7000-8000-000000000040",
          "SysName": "Process area",
          "Order": 1,
          "Level": 1,
          "Name": { "1033": "Process area" },
          "Description": { "1033": "The highest level" },
          "Icon": "AccountTree",
          "Color": "#1976D2"
        }
      ],
      "Shapes": [
        {
          "Id": "0193f1c2-0000-7000-8000-000000000050",
          "SysName": "User task",
          "Order": 1,
          "Name": { "1033": "User task" },
          "Type": "Task",
          "SubType": "User",
          "Icon": "Person",
          "Color": "#388E3C"
        }
      ],
      "AttributeGroups": [
        {
          "Id": "0193f1c2-0000-7000-8000-000000000010",
          "SysName": "General",
          "Order": 1,
          "System": false,
          "Name": { "1033": "General" },
          "Attributes": [
            {
              "Id": "0193f1c2-0000-7000-8000-000000000031",
              "SysName": "Priority",
              "Order": 1,
              "System": false,
              "Name": { "1033": "Priority", "3082": "Prioridad" },
              "Description": { "1033": "How important the process is" },
              "DataType": "SingleSelectionValue",
              "Source": { "Values": ["Low", "Medium", "High"] },
              "MultiCulture": false,
              "Readonly": false,
              "Searchable": true
            }
          ]
        }
      ]
    }
  ]
}
```

- `Cultures` and the keys of `Name` and `Description` are Windows culture numbers (LCIDs). See 007.
- `Source` is `null`, `{ "FacetId": "..." }`, `{ "Values": ["..."] }`, or for CascadingValues `{ "Values": [ { "Value": "Europe", "Children": [ { "Value": "Spain", "Children": [] } ] } ] }`.
- `Hierarchies` are the levels of the Hierarchy tab.

## Edge Cases & Failure Modes

- Save is pressed twice at once: one version is created.
- A version file or `InitialDesign.json` that can't be read: the app doesn't start and names the file. **[Proposed]**
- The file cannot be written: no version is created, the changes stay in memory, and the error is shown.

## Acceptance Criteria

- **AC-1** Given a design that was never saved, when I Save and confirm, then `design-{Version}.json` contains the complete design and the screen shows that version.
- **AC-2** Given a version and a later change, when I Save, then a second file is created and the first is unchanged.
- **AC-3** Given no changes since the last version, then Save is disabled.
- **AC-4** Given I edited an item and reloaded the page without saving, then I see the latest version without my change.
- **AC-5** Given a Facet with Diagram off that still has shapes in memory, when I Save, then its `Shapes` list in the file is empty.
- **AC-6** Given a renamed attribute, when I Save, then it has the same ID as in the previous version.
- **AC-7** Given the folder is not writable, when I Save, then I see an error and no version is created.
- **AC-8** Given no version, when I open the Designer, then it shows the contents of `InitialDesign.json`.
- **AC-9** Given a version, then the version is shown and `InitialDesign.json` is not used.
- **AC-10** Given an edit that was not saved, when I reload or close the page, then the browser asks me to confirm. Without one, it does not ask.
