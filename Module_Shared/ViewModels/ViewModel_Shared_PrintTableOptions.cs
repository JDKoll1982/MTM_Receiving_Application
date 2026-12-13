using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Drawing;
using System.Linq;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MTM_Receiving_Application.Module_Core.Models.Core;
using MTM_Receiving_Application.Module_Shared.Contracts;
using MTM_Receiving_Application.Module_Shared.Enums;
using MTM_Receiving_Application.Module_Shared.Helpers;
using MTM_Receiving_Application.Module_Shared.Models.Printing;

namespace MTM_Receiving_Application.Module_Shared.ViewModels;

/// <summary>
/// The shaping controls a table-shaped document gets in the preview: which columns show and in what
/// order, how the rows sort, whether a corrections column is added, the page count that follows, and
/// `Export to Excel` (FR-019, FR-026, FR-027, FR-028, FR-029, FR-031).
/// </summary>
public partial class ViewModel_Shared_PrintTableOptions : ObservableObject
{
    private readonly Model_PrintDocument _document;
    private readonly Model_PrintOptions _options;
    private readonly RectangleF _area;
    private readonly IService_SharedPrintExcelExporter? _exporter;

    /// <summary>Creates the controls for one table-shaped document.</summary>
    /// <param name="document">The document being shaped.</param>
    /// <param name="options">The options that will be handed to the renderer and the exporter.</param>
    /// <param name="area">The page area the plan is laid out into, in millimetres.</param>
    /// <param name="exporter">What writes the workbook, when one is supplied.</param>
    public ViewModel_Shared_PrintTableOptions(
        Model_PrintDocument document,
        Model_PrintOptions options,
        RectangleF area,
        IService_SharedPrintExcelExporter? exporter = null
    )
    {
        _document = document ?? throw new ArgumentNullException(nameof(document));
        _options = options ?? throw new ArgumentNullException(nameof(options));
        _area = area;
        _exporter = exporter;

        // The controls open on what the options already hold, so a surface that pre-sorts a report keeps
        // the sort it set.
        SortColumnKey = options.SortColumnKey;
        SortDescending = options.SortDescending;
        IncludeCorrectionsColumn = options.IncludeCorrectionsColumn;

        var block = TableBlock();

        foreach (var column in block?.Columns ?? (Model_PrintColumn[])[])
        {
            Columns.Add(
                new ViewModel_SharedPrintColumnRow(
                    column.Key,
                    column.Header,
                    isVisible: true,
                    ShowColumn,
                    HideColumn,
                    MoveUp,
                    MoveDown
                )
            );
        }

        RefreshSortOptions();
        RefreshPageCount();
    }

    /// <summary>The columns, in on-screen order, each with its tick.</summary>
    public ObservableCollection<ViewModel_SharedPrintColumnRow> Columns { get; } = [];

    /// <summary>The visible columns a sort may name.</summary>
    public ObservableCollection<Model_PrintColumn> SortOptions { get; } = [];

    /// <summary>How many pages the document makes with the choices as they stand.</summary>
    public int PageCount { get; private set; }

    /// <summary>The column the rows sort by, or <c>null</c> for the document's own order.</summary>
    [ObservableProperty]
    public partial string? SortColumnKey { get; set; }

    /// <summary>True to sort from the top down.</summary>
    [ObservableProperty]
    public partial bool SortDescending { get; set; }

    /// <summary>True to append the empty corrections column.</summary>
    [ObservableProperty]
    public partial bool IncludeCorrectionsColumn { get; set; }

    /// <summary>The sentence the controls show after an export.</summary>
    [ObservableProperty]
    public partial string ResultText { get; set; } = string.Empty;

    /// <summary>
    /// What to tell the host after a change: the pages have to be redrawn, because the columns, the
    /// order, the sort or the corrections column all change what fits on a page.
    /// </summary>
    public Action? Changed { get; set; }

    /// <summary>True when the document has a table to shape at all.</summary>
    public bool HasTable => TableBlock() is not null;

    /// <summary>
    /// Whether these controls belong on the page: a table-shaped print type whose document holds a table
    /// block. A report of a chart and summary lines has none, so it gets none (FR-030, SC-004).
    /// </summary>
    /// <param name="document">The document about to be previewed.</param>
    /// <returns><c>true</c> when the controls belong.</returns>
    public static bool BelongsTo(Model_PrintDocument document) =>
        document?.Blocks?.Any(block => block.Kind == Enum_PrintBlockKind.Table) == true;

    /// <summary>Recomputes the page count with the choices as they stand.</summary>
    public void RefreshPageCount()
    {
        PageCount = Helper_SharedPrintTablePageRenderer.BuildPlan(_document, _options, _area).Count;

        OnPropertyChanged(nameof(PageCount));
        Changed?.Invoke();
    }

    /// <summary>Exports the table as the controls leave it.</summary>
    /// <param name="path">Where to write the workbook.</param>
    /// <returns>The outcome.</returns>
    public async Task<Model_Dao_Result> ExportAsync(string path)
    {
        if (_exporter is null)
        {
            ResultText = "Exporting is not available here.";
            return Model_Dao_Result_Factory.Failure("Exporting is not available here.");
        }

        ApplyToOptions();

        var result = await _exporter.ExportAsync(path, _document, _options);

        ResultText = result.Success
            ? $"Exported to {path}."
            : $"The export failed: {result.ErrorMessage}";

        return result;
    }

    partial void OnIncludeCorrectionsColumnChanged(bool value)
    {
        ApplyToOptions();
        RefreshPageCount();
    }

    partial void OnSortColumnKeyChanged(string? value)
    {
        ApplyToOptions();
        RefreshPageCount();
    }

    partial void OnSortDescendingChanged(bool value)
    {
        ApplyToOptions();
        RefreshPageCount();
    }

    private void ShowColumn(string key)
    {
        ChangeColumn(key, visible: true);
    }

    private void HideColumn(string key)
    {
        ChangeColumn(key, visible: false);
    }

    private void ChangeColumn(string key, bool visible)
    {
        var row = Columns.FirstOrDefault(candidate => candidate.Key == key);

        if (row is null)
        {
            return;
        }

        // The last visible column cannot be hidden: an empty table is not a view of anything. The row's
        // own tick has already moved by the time this runs, so the count leaves it out.
        if (!visible && Columns.Count(candidate => candidate.IsVisible && candidate.Key != key) == 0)
        {
            row.RestoreVisibility();
            return;
        }

        row.SetVisibilitySilently(visible);

        ApplyToOptions();
        RefreshSortOptions();
        RefreshPageCount();
    }

    private void MoveUp(string key)
    {
        var index = IndexOf(key);

        if (index > 0)
        {
            Columns.Move(index, index - 1);
            AfterOrderChanged();
        }
    }

    private void MoveDown(string key)
    {
        var index = IndexOf(key);

        if (index >= 0 && index < Columns.Count - 1)
        {
            Columns.Move(index, index + 1);
            AfterOrderChanged();
        }
    }

    private void AfterOrderChanged()
    {
        ApplyToOptions();
        RefreshSortOptions();
        RefreshPageCount();
    }

    private int IndexOf(string key)
    {
        for (var index = 0; index < Columns.Count; index++)
        {
            if (Columns[index].Key == key)
            {
                return index;
            }
        }

        return -1;
    }

    private void RefreshSortOptions()
    {
        var visible = Columns.Where(column => column.IsVisible).ToList();

        SortOptions.Clear();

        foreach (var column in visible)
        {
            var model = (TableBlock()?.Columns ?? (Model_PrintColumn[])[]).FirstOrDefault(candidate =>
                candidate.Key == column.Key
            );

            if (model is not null)
            {
                SortOptions.Add(model);
            }
        }

        // A sort whose column was just hidden falls back to the first visible one.
        if (
            !string.IsNullOrWhiteSpace(SortColumnKey)
            && visible.All(column => column.Key != SortColumnKey)
        )
        {
            SortColumnKey = visible.Count > 0 ? visible[0].Key : null;
            OnPropertyChanged(nameof(SortColumnKey));
        }
    }

    private void ApplyToOptions()
    {
        _options.VisibleColumns = Columns
            .Where(column => column.IsVisible)
            .Select(column => column.Key)
            .ToList();

        _options.SortColumnKey = SortColumnKey;
        _options.SortDescending = SortDescending;
        _options.IncludeCorrectionsColumn = IncludeCorrectionsColumn;
    }

    private Model_PrintBlock? TableBlock() =>
        (_document.Blocks ?? (Model_PrintBlock[])[]).FirstOrDefault(block => block.Kind == Enum_PrintBlockKind.Table);

    /// <summary>Reloads the page count and the export wording after an outside change.</summary>
    [RelayCommand]
    private void Refresh()
    {
        ApplyToOptions();
        RefreshSortOptions();
        RefreshPageCount();
    }
}
