using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using MTM_Receiving_Application.Module_LabelPrinting.Labels.Receiving;
using MTM_Receiving_Application.Module_LabelPrinting.Models;
using MTM_Receiving_Application.Module_Shared.Contracts;
using MTM_Receiving_Application.Module_Shared.Enums;
using MTM_Receiving_Application.Module_Shared.Models.Printing;
using MTM_Receiving_Application.Module_Shared.Settings;
using MTM_Receiving_Application.Module_Shared.ViewModels;
using Xunit;

namespace MTM_Receiving_Application.Tests.Unit.Module_Shared.ViewModels;

/// <summary>
/// One control offers the ordinary print, the preview, the actions a surface adds, and the LABELVIEW
/// fallback a label still has, so one action reaches the preview with no modifier key and no second
/// action beside it (FR-014, FR-016, FR-054, SC-011, SC-013).
/// </summary>
public sealed class ViewModel_Shared_PrintControlTests
{
    [Fact]
    public void Constructor_ShouldOfferTheOrdinaryPrintFirst_WhenTheLauncherIsRegistered()
    {
        var control = PrintControlTestDoubles.CreateControl();

        control.MenuItems.Should().NotBeEmpty();
        control.MenuItems[0].Label.Should().Be("Print");
        control.MenuItems[0].IsPrimaryAction.Should().BeTrue();
        control.MenuItems.Count(item => item.IsPrimaryAction).Should().Be(1);
    }

    [Fact]
    public void Constructor_ShouldOfferThePreview_WhenTheLauncherIsRegistered()
    {
        PrintControlTestDoubles
            .CreateControl()
            .MenuItems.Should()
            .Contain(item => item.ActionKey == ViewModel_Shared_PrintControl.PreviewActionKey);
    }

    [Fact]
    public void Constructor_ShouldNotOfferThePreview_WhenNoLauncherIsRegistered()
    {
        PrintControlTestDoubles
            .CreateControl(withLauncher: false)
            .MenuItems.Should()
            .NotContain(item => item.ActionKey == ViewModel_Shared_PrintControl.PreviewActionKey);
    }

    [Fact]
    public async Task RunAsync_ShouldRunTheSurfacesOwnPrint_WhenThePreviewIsChosenAndTheSurfaceBuildsNoRequest()
    {
        var runs = 0;

        var control = ViewModel_Shared_PrintControl.ForSurface(
            PrintTypeCatalog.NormalPrintPaperKey,
            "This report",
            new RecordingPrintPreviewLauncher(),
            printAction: () =>
            {
                runs++;
                return Task.FromResult(PrintControlTestDoubles.Sent(1));
            }
        );

        await control.RunAsync(ViewModel_Shared_PrintControl.PreviewActionKey);

        runs.Should().Be(1);
        control.Result.Should().NotBeNull();
        control.Result!.Outcome.Should().Be(Enum_PrintJobOutcome.Sent);
    }

    [Fact]
    public void Constructor_ShouldOfferTheSurfacesOwnAction_WhenTheSurfaceHasOne()
    {
        var mini = new Model_PrintControlItem("Print Mini Label", "mini", IsPrimaryAction: false);

        PrintControlTestDoubles
            .CreateControl(surfaceItems: [mini])
            .MenuItems.Should()
            .Contain(item => item.Label == "Print Mini Label");
    }

    [Fact]
    public void Constructor_ShouldNameTheLabelViewFallback_WhenTheLabelHasNoNativeLayout()
    {
        var control = PrintControlTestDoubles.CreateControl(labelKey: LabelCatalog.MasterKey);

        var fallback = control.MenuItems.Single(item =>
            item.ActionKey == ViewModel_Shared_PrintControl.LabelViewFallbackActionKey
        );

        fallback.Label.Should().Contain("Expo - Receiving Master Label App ver 1.0");
    }

    [Fact]
    public void Constructor_ShouldOfferNoFallback_WhenTheLabelIsNative()
    {
        PrintControlTestDoubles
            .CreateControl(labelKey: LabelCatalog.ReceivingKey)
            .MenuItems.Should()
            .NotContain(item =>
                item.ActionKey == ViewModel_Shared_PrintControl.LabelViewFallbackActionKey
            );
    }

    [Fact]
    public void Constructor_ShouldNameTheScopeWithItsCount_WhenItIsBuilt()
    {
        var control = PrintControlTestDoubles.CreateControl(scopeName: "This receipt", scopeCount: 12);

        control.ScopeName.Should().Be("This receipt");
        control.ScopeCount.Should().Be(12);
        control.ScopeText.Should().Be("This receipt (12)");
    }
}

/// <summary>The doubles every print control test shares.</summary>
internal static class PrintControlTestDoubles
{
    public static ViewModel_Shared_PrintControl CreateControl(
        RecordingPrintPreviewLauncher? launcher = null,
        Func<Model_PrintPreviewRequest>? buildRequest = null,
        string? labelKey = null,
        IReadOnlyList<Model_PrintControlItem>? surfaceItems = null,
        string scopeName = "This receipt",
        int scopeCount = 3,
        Func<string, Task>? labelViewFallback = null,
        bool withLauncher = true,
        IService_SharedPrintSettings? settings = null,
        IService_SharedPrintWindowLauncher? windowLauncher = null
    ) =>
        new(
            PrintTypeCatalog.NormalLabelsKey,
            scopeName,
            scopeCount,
            buildRequest ?? (() => Request(scopeCount)),
            withLauncher ? (launcher ?? new RecordingPrintPreviewLauncher()) : null,
            labelViewFallback,
            labelKey,
            surfaceItems,
            help: null,
            printAction: null,
            surfaceAction: null,
            primaryLabel: null,
            settings: settings,
            requesterPage: null,
            windowLauncher: windowLauncher
        );

    public static Model_PrintPreviewRequest Request(int pages)
    {
        var layouts = new List<Model_LabelLayout>();

        for (var index = 0; index < pages; index++)
        {
            layouts.Add(
                Label_ReceivingTemplate.Create(
                    new Model_ReceivingLabelContent
                    {
                        PartId = $"TEST-{961614 + index}",
                        Quantity = 2400,
                    },
                    logoPath: System.IO.Path.Combine(
                        System.IO.Path.GetTempPath(),
                        "mtm-label-tests",
                        "no-logo.png"
                    )                )
            );
        }

        var document = new Model_PrintDocument(
            Enum_PrintDocumentKind.Label,
            "Receiving labels",
            PrintTypeCatalog.NormalLabelsKey,
            Pages: layouts
        );

        return new Model_PrintPreviewRequest(
            document,
            document.PrintTypeKey,
            IntPtr.Zero,
            RetainedJob: document,
            CancellationToken: default
        );
    }

    public static Model_PrintJobResult Sent(int pages, string printer = "Receiving Printer") =>
        new()
        {
            JobId = "job-test",
            Outcome = Enum_PrintJobOutcome.Sent,
            PrintTypeKey = PrintTypeCatalog.NormalLabelsKey,
            PrinterName = printer,
            PageCount = pages,
            Copies = 1,
        };

    public static Model_PrintJobResult Cancelled() =>
        new() { JobId = "job-test", Outcome = Enum_PrintJobOutcome.Cancelled };

    public static Model_PrintJobResult Refused(string message) =>
        new()
        {
            JobId = "job-test",
            Outcome = Enum_PrintJobOutcome.Refused,
            PrinterName = "Receiving Printer",
            Message = message,
        };
}

/// <summary>Records every request and answers with the scripted result.</summary>
internal sealed class RecordingPrintPreviewLauncher : IService_SharedPrintPreviewLauncher
{
    public List<Model_PrintPreviewRequest> Requests { get; } = [];

    public Func<Model_PrintPreviewRequest, Task<Model_PrintJobResult>>? Handler { get; set; }

    public Task<Model_PrintJobResult> ShowAsync(Model_PrintPreviewRequest request)
    {
        Requests.Add(request);

        return Handler?.Invoke(request)
            ?? Task.FromResult(
                PrintControlTestDoubles.Sent(request.Document.Pages?.Count ?? 0)
            );
    }
}
