using System;
using System.Linq;
using System.Threading.Tasks;
using ClosedXML.Excel;
using MTM_Receiving_Application.Module_Core.Models.Core;
using MTM_Receiving_Application.Module_Shared.Contracts;
using MTM_Receiving_Application.Module_Shared.Enums;
using MTM_Receiving_Application.Module_Shared.Helpers;
using MTM_Receiving_Application.Module_Shared.Models.Printing;

namespace MTM_Receiving_Application.Module_Shared.Services;

/// <summary>
/// Writes the table an operator shaped on screen to a workbook: the visible columns in on-screen order,
/// the rows in the order shown, and the corrections column when it was asked for (FR-029, FR-032).
/// </summary>
/// <remarks>
/// The columns and rows come from the same two calls the page renderer uses, so a hidden column cannot
/// be in the file and a sort cannot differ between the page and the workbook.
/// </remarks>
public sealed class Service_SharedPrintExcelExporter : IService_SharedPrintExcelExporter
{
    /// <inheritdoc />
    public Task<Model_Dao_Result> ExportAsync(
        string path,
        Model_PrintDocument document,
        Model_PrintOptions options
    )
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            return Task.FromResult(
                Model_Dao_Result_Factory.Failure("No file was named for the export.")
            );
        }

        ArgumentNullException.ThrowIfNull(document);
        ArgumentNullException.ThrowIfNull(options);

        var block = (document.Blocks ?? (Model_PrintBlock[])[]).FirstOrDefault(candidate =>
            candidate.Kind == Enum_PrintBlockKind.Table
        );

        if (block is null)
        {
            return Task.FromResult(
                Model_Dao_Result_Factory.Failure("This document has no table to export.")
            );
        }

        var columns = Helper_SharedPrintTablePageRenderer.ResolveColumns(block, options);
        var rows = Helper_SharedPrintTablePageRenderer.ResolveRows(block, options, columns);

        if (rows.Count == 0)
        {
            return Task.FromResult(
                Model_Dao_Result_Factory.Failure("There are no rows to export.")
            );
        }

        try
        {
            using var workbook = new XLWorkbook();
            var sheet = workbook.AddWorksheet(SheetNameFor(document.Title));

            for (var column = 0; column < columns.Count; column++)
            {
                sheet.Cell(1, column + 1).Value = columns[column].Header;
                sheet.Cell(1, column + 1).Style.Font.Bold = true;
            }

            for (var row = 0; row < rows.Count; row++)
            {
                for (var column = 0; column < columns.Count; column++)
                {
                    var text = column < rows[row].Count ? rows[row][column] : string.Empty;

                    sheet.Cell(row + 2, column + 1).Value = text;
                }
            }

            sheet.SheetView.FreezeRows(1);
            sheet.Columns().AdjustToContents();

            workbook.SaveAs(path);

            return Task.FromResult(Model_Dao_Result_Factory.Success());
        }
        catch (Exception exception)
        {
            return Task.FromResult(
                Model_Dao_Result_Factory.Failure($"The workbook could not be written: {exception.Message}")
            );
        }
    }

    /// <summary>A worksheet name that Excel will accept.</summary>
    private static string SheetNameFor(string title)
    {
        var cleaned = new string(
            (title ?? string.Empty)
                .Where(character => character is not ('\\' or '/' or '*' or '?' or ':' or '[' or ']'))
                .ToArray()
        );

        return string.IsNullOrWhiteSpace(cleaned) ? "Report" : cleaned[..Math.Min(31, cleaned.Length)];
    }
}
