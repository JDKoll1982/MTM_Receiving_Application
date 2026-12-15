using System.Collections.Generic;
using FluentAssertions;
using MTM_Receiving_Application.Module_Core.Helpers.Master;
using MTM_Receiving_Application.Module_Core.Models.Master;
using Xunit;

namespace MTM_Receiving_Application.Tests.Unit.Module_Core.Helpers.Master;

public sealed class Helper_MasterLabelPackageSummaryTests
{
    [Fact]
    public void Build_ShouldSummarizeEachPackageSize_WhenRowsShareAPackageType()
    {
        var rows = new List<Model_MasterLabelSourceRow>
        {
            Row("Boxes", packages: 5, perPackage: 60m, unit: "EA"),
            Row("Boxes", packages: 1, perPackage: 18m, unit: "EA"),
        };

        Helper_MasterLabelPackageSummary
            .Build(rows)
            .Should()
            .Be("Boxes: 6 (5 @ 60 EA, 1 @ 18 EA)");
    }

    [Fact]
    public void Build_ShouldCombineIdenticalPackageSizes_WhenSeveralRowsMatch()
    {
        var rows = new List<Model_MasterLabelSourceRow>
        {
            Row("Skids", packages: 2, perPackage: 50m, unit: "EA"),
            Row("Skids", packages: 3, perPackage: 50m, unit: "EA"),
        };

        Helper_MasterLabelPackageSummary
            .Build(rows)
            .Should()
            .Be("Skids: 5 (5 @ 50 EA)");
    }

    [Fact]
    public void Build_ShouldListEveryPackageType_WhenRowsUseMoreThanOne()
    {
        var rows = new List<Model_MasterLabelSourceRow>
        {
            Row("Boxes", packages: 2, perPackage: 60m, unit: "EA"),
            Row("Skids", packages: 1, perPackage: 18m, unit: "EA"),
        };

        Helper_MasterLabelPackageSummary
            .Build(rows)
            .Should()
            .Be("Boxes: 2 (2 @ 60 EA); Skids: 1 (1 @ 18 EA)");
    }

    [Fact]
    public void Build_ShouldReturnEmpty_WhenRowsHaveNoPackageDetails()
    {
        Helper_MasterLabelPackageSummary
            .Build((Model_MasterLabelSourceRow[])[Row(string.Empty, 0, 0m, "EA")])
            .Should()
            .BeEmpty();
        Helper_MasterLabelPackageSummary.Build(null).Should().BeEmpty();
    }

    private static Model_MasterLabelSourceRow Row(
        string packageTypeName,
        int packages,
        decimal perPackage,
        string unit
    ) =>
        new()
        {
            Module = "Receiving",
            SourceRowId = "TEST-1",
            LoadNumber = "1",
            WeightQuantity = packages * perPackage,
            PackageTypeName = packageTypeName,
            PackagesPerLoad = packages,
            WeightPerPackage = perPackage,
            UnitOfMeasure = unit,
            PoNumber = "TEST-PO",
            PartId = "TEST-PART",
            Location = "TEST-LOC",
            OperatorEmployeeNumber = 6229,
        };
}
