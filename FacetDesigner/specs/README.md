# Facet Designer: overview

**Status:** Approved (2026-12-24), changed 2026-12-26
**Date:** 2026-12-24

The Facet Designer lets a person define **Facets** (entities) with their attributes, hierarchy levels and shapes, then save that design as a JSON file.

**The JSON file is the Designer's only output.** Other services validate it against existing data, apply updates and run the resulting application. The Designer doesn't know or restrict what they do with it. It only makes sure the design is consistent in itself, for example that names are unique and every reference points to something that exists.

## How to read these specs

- Unmarked statements come from the project notes (`FacetModel.txt`, `ProjectPlan.txt`), the screen mock of 2026-12-24, the changes requested on 2026-12-25, or decisions made in conversation. Where they differ, the newest wins.
- **[Proposed]** marks something added while writing, which still needs a yes or no. Approving a spec accepts its proposals.
- Status goes Draft → In Review → Approved. No feature is built from a spec that isn't Approved, and a change in behaviour starts with a change to the spec.

## Specs

| Spec | Feature | Status |
|---|---|---|
| [001](001-manage-facets.md) | Main screen and Facets | Approved |
| [002](002-manage-attribute-groups.md) | Attribute groups | Approved |
| [003](003-manage-attributes.md) | Attributes tab | Approved |
| [004](004-publish-design.md) | Save a design version as JSON | Approved |
| [005](005-manage-hierarchy.md) | Hierarchy tab | Approved |
| [006](006-manage-shapes.md) | Shapes tab | Approved |
| [007](007-languages.md) | Languages and translated text | Approved |

## Screen

```text
+-------------------------------------------------------------------------------------+
| Facet Designer  Facets  Settings    (Draft) [Save] design-….json  unsaved           |
+-------------------------------------------------------------------------------------+
| Facets  [New]                          | [ Attributes ] [ Hierarchy ] [ Shapes ]    |
| SysName          Hier. Diag. Vers.     | Groups [New]  | Attributes [New]           |
| Applications      off   off  off       | >General      | SysName DataType ... [E][D]|
| Organizations     on    off  off [E][D]|  History      | Purpose Text         [E][D]|
| >Processes (1/3)  on    on   on        |               | Systems Facets             |
| Inputs/Outputs    off   off  off [E][D]|               |                            |
|                                        |                                            |
|                                        |                                            |
+-------------------------------------------------------------------------------------+
```

- In every grid, clicking anywhere in a row, or using any control in it, selects and highlights the row. A selected Facet shows its tabs.
- Clicking a SysName also opens its translations (007).
- **Attributes** is always shown. **Hierarchy** is shown only when the Facet's Hierarchy is on, and **Shapes** only when its Diagram is on. Versionable has no tab.
- **New** and **Edit** open a popup. **Delete** asks for confirmation.
- Every grid has the same two actions, Edit and Delete. System items have none but can be translated, and the screens never show the System flag.
- Hierarchy, Diagram and Versionable are switches in the Facets grid, green when on.
- The top bar has a menu: **Facets** (this screen), **Settings** (007, the languages).
- Translated text in a grid is followed by a gray count such as (1/3). See 007.
- The top bar also has the Draft switch, **Save**, and the name of the design file (004).
- On a wide screen the Facets panel is 500 pixels wide, and the groups list takes a quarter of the Attributes tab.

## Terms

| Term | Meaning |
|---|---|
| Facet | A user-defined entity, such as Processes or Applications |
| Attribute | A field of a Facet. It holds a value or refers to other Facets |
| System item | A Facet, group or attribute that comes with the Designer. It can only be translated. See 001 to 003 |
| SysName | The untranslated name of an item, which the program shows and uses |
| Working copy | The design a user is editing, held in memory until Save |
| Design version | An unchangeable copy of a working copy, named by the moment it was created with Save |
| Design file | The JSON file for a design version |

## Decisions

| # | Decision | Source |
|---|---|---|
| D1 | No Entity-Attribute-Value data model | Conversation |
| D2 | Vertical Slice Architecture, developed from specs | Conversation |
| D3 | Blazor Server with MudBlazor | Conversation |
| D4 | .NET 10 | **[Proposed]** from "10 or 11", because 10 is the LTS release |
| D5 | The Designer only generates the JSON. Other services handle its effects, so any design change is allowed at any time | Conversation |
| D6 | The Facets Compiler can be added later | Conversation |
| D7 | Every item has a permanent ID that is never reused, so other services can tell a rename from a delete and re-create | **[Proposed]** |
| D8 | No database. The versions are JSON files in a configured folder. There is no draft file | Conversation |
| D9 | One design per Designer | **[Proposed]** |
| D10 | No sign-in in the first release, so it must not be reachable from the internet. Entra ID comes later | **[Proposed]** |
| D11 | Controls that another application could use live in a separate project, `BetterProcessDesigner.Common`, which knows nothing about Facets | Changes of 2026-12-25 |

## Architecture

Each feature is one slice containing its popup, request, validation, handler and tests. Slices don't call each other. **[Proposed]** layout:

```text
FacetDesigner/
  specs/
  src/FacetDesigner/
    Features/
      Facets/  AttributeGroups/  Attributes/  Hierarchy/  Shapes/  Languages/  Versions/
    Domain/        the design model
    Storage/       reads and writes the JSON files
  src/BetterProcessDesigner.Common/
                   translation controls, new-name icon, popup frame
  tests/FacetDesigner.Tests/
```

## Rules shared by every slice

All **[Proposed]**:

- **Working copy:** confirming a popup or a deletion changes the user's copy in memory. Only Save writes a file (004).
- **Safe writing:** a file is written under a temporary name and then renamed, so nobody reads half a file.
- **Errors** are shown in the popup, which stays open, and nothing is saved.
- **Order.** Every Facet, group, attribute, level and shape has an order within its parent: attributes within their group. Grids and dropdowns follow it. Dragging a row onto another gives it that row's place, System items included. New items, and attributes that change group, go to the end. Deleting or moving renumbers the rest, 1, 2, 3…
- **Names** are trimmed, 1 to 100 characters, and compared without regard to case. That goes for SysNames; translations are optional and need not be unique.
- **Icon/Color:** the icon is picked from MudBlazor's Material icons and stored by name. The color is stored as `#RRGGBB`. Both are optional.

## Out of scope for the first release

- Drawing diagrams, defining workflows, and reports
- The Facets Compiler, Ops Central, provisioning and environments
- Everything other services do with the file
