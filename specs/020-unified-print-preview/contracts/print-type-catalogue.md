# Contract: print-type catalogue

`PrintTypeCatalog` and `LabelCatalog`, both static, both in `Module_Shared/Settings`. One definition read by every surface, the `Printing` page and the tests (FR-033, SC-004).

## Shape

```csharp
public static class PrintTypeCatalog
{
    public static IReadOnlyList<Model_PrintTypeDefinition> All { get; }
    public static Model_PrintTypeDefinition Get(string printTypeKey);
    public static bool TryGet(string printTypeKey, out Model_PrintTypeDefinition definition);
}

public static class LabelCatalog
{
    public static IReadOnlyList<Model_LabelDefinition> All { get; }
    public static Model_LabelDefinition Get(string labelKey);
    public static Model_PrintTypeDefinition PrintTypeFor(string labelKey);
}
```

Both throw on an unknown key and neither falls back to a guessed default: a surface naming a print type that does not exist is a build-time defect, and the tests assert the three required keys and the six required labels exist.

## The three print types

| Key | Display name | Shape | Default paper | Default orientation | Uses tray |
|---|---|---|---|---|---|
| `normal-labels` | `normal labels` | Label | label stock | landscape | yes |
| `mini-labels` | `mini labels` | Label | the Zebra's own stock | portrait | no |
| `normal-print-paper` | `normal print paper` | Table | Letter | portrait | yes |

The display names are fixed strings and must not be recased, pluralised or reworded. `mini labels` is the Zebra print type and never applies a tray (FR-034, FR-035). `MaximumCopies` is 50 on every entry, matching `Model_PrintSetup.MaximumCopies`.

## Which surface prints as which type

All eighteen surfaces in FR-002 name one entry. The six label entries below print as `normal-labels` or `mini-labels`; the three reprint pages print as the type their own label prints as; the remaining nine print as `normal-print-paper`.

| Surface | Print type |
|---|---|
| Receiving label, master label, dunnage label, Volvo label | `normal-labels` |
| Receiving mini label, mini dunnage label | `mini-labels` |
| Receiving, dunnage and Volvo reprint pages | the type their label prints as |
| Lot marking, material availability board, its incoming-details and work-order-details dialogs, dunnage book preview, edit-mode batch report, end-of-day report, delivery schedule tool print, receiving analytics tool print | `normal-print-paper` |

`normal-print-paper` is table-shaped, and a table-shaped document may be a chart and a few lines rather than a table. The print type decides the paper, the printer and whether the column controls are offered; the document decides what is drawn on it.

## The six label entries

| Label key | Print type | Native layout |
|---|---|---|
| `Receiving` | `normal-labels` | exists (`Label_ReceivingTemplate`) |
| receiving mini label | `mini-labels` | to be authored |
| master label | `normal-labels` | to be authored |
| dunnage label | `normal-labels` | to be authored |
| mini dunnage label | `mini-labels` | to be authored |
| Volvo label | `normal-labels` | to be authored |

Each entry carries `TemplateRevision`, `IsNativeReady`, `OffersLabelViewFallback` and `VerificationFixture` (FR-076). A fallback stays offered, named in the print control's menu, until that label passes its data, visual and physical checks and its owner signs off; retirement is per label (FR-077). `Label_ReceivingTemplate.LabelKey` is `Receiving` and `Label_ReceivingTemplate.LabelName` is `Expo - Receiving Label App ver 1.1`; the catalogue copies those strings rather than restating them.

## What the catalogue decides

- Whether the column list, sort, corrections and `Export to Excel` may exist at all (FR-030). A label print type shows none of them (FR-022, SC-004). On a table type the document decides: a body with no table block shows none of them either, so a chart-and-lines report has no shaping controls.
- Which settings key a setup is stored under: `Printing.{Key}.PrintSetup`.
- Whether a saved tray is applied (FR-035).
- Whether the print control's menu offers a LABELVIEW fallback, and what it is called (FR-054).
- Which print type a legacy `<LabelKey>.PrintSetup` row migrates to (FR-044).

## What the tests code against

The three display names exactly as written above; three entries with distinct keys; every label resolving to an existing print type; a label-shaped type reporting `Shape == Label` so no table control can appear; `mini-labels` reporting `UsesTray == false`; every label carrying a non-empty `TemplateRevision` and `VerificationFixture`.
