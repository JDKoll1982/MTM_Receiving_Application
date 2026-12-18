using System.Linq;
using FluentAssertions;
using MTM_Receiving_Application.Module_Shared.Enums;
using MTM_Receiving_Application.Module_Shared.Settings;
using Xunit;

namespace MTM_Receiving_Application.Tests.Unit.Module_Shared.Printing;

/// <summary>
/// The label catalogue is what makes the print control honest: a surface asks it what a label prints as
/// and whether its native layout exists, never a hard-coded list (FR-034, FR-035, FR-076).
/// </summary>
public sealed class LabelCatalogTests
{
    [Fact]
    public void All_ShouldResolveEveryLabelToARealPrintType_WhenReadFromTheCatalogue()
    {
        var printTypeKeys = PrintTypeCatalog.All.Select(definition => definition.Key).ToList();

        LabelCatalog.All.Should().OnlyContain(label => printTypeKeys.Contains(label.PrintTypeKey));
    }

    [Fact]
    public void All_ShouldCarryARevisionAndAFixture_WhenAnyLabelIsRead()
    {
        LabelCatalog
            .All.Should()
            .OnlyContain(label =>
                !string.IsNullOrWhiteSpace(label.TemplateRevision)
                && !string.IsNullOrWhiteSpace(label.VerificationFixture)
            );
    }

    [Fact]
    public void All_ShouldHoldEveryLabelTheApplicationPrints_WhenReadFromTheCatalogue()
    {
        LabelCatalog
            .All.Select(label => label.LabelKey)
            .Should()
            .BeEquivalentTo(
                "Receiving",
                "ReceivingMini",
                "Master",
                "Dunnage",
                "DunnageMini",
                "Volvo",
                "MiniPartLabel",
                "LotCodeCards",
                "RackLabel",
                "HomeLocation",
                "DieLocation",
                "Message"
            );
    }

    [Fact]
    public void PrintTypeFor_ShouldReturnALabelShapedType_WhenTheReceivingLabelIsRead()
    {
        LabelCatalog.PrintTypeFor("Receiving").Shape.Should().Be(Enum_PrintTypeShape.Label);
    }

    [Fact]
    public void PrintTypeFor_ShouldReturnTheMiniLabelsType_WhenTheMiniLabelIsRead()
    {
        LabelCatalog.PrintTypeFor("ReceivingMini").Key.Should().Be(PrintTypeCatalog.MiniLabelsKey);
        LabelCatalog.PrintTypeFor("DunnageMini").Key.Should().Be(PrintTypeCatalog.MiniLabelsKey);
        LabelCatalog.PrintTypeFor("MiniPartLabel").Key.Should().Be(PrintTypeCatalog.MiniLabelsKey);
    }

    [Fact]
    public void PrintTypeFor_ShouldReturnTheMiniLabelsType_WhenTheRackLabelIsRead()
    {
        LabelCatalog.PrintTypeFor("RackLabel").Key.Should().Be(PrintTypeCatalog.MiniLabelsKey);
    }

    [Fact]
    public void PrintTypeFor_ShouldReturnTheMiniLabelsType_WhenTheHomeLocationLabelIsRead()
    {
        LabelCatalog.PrintTypeFor("HomeLocation").Key.Should().Be(PrintTypeCatalog.MiniLabelsKey);
    }

    [Fact]
    public void PrintTypeFor_ShouldReturnTheMiniLabelsType_WhenTheDieLocationLabelIsRead()
    {
        LabelCatalog.PrintTypeFor("DieLocation").Key.Should().Be(PrintTypeCatalog.MiniLabelsKey);
    }

    [Fact]
    public void PrintTypeFor_ShouldReturnTheMiniLabelsType_WhenTheMessageLabelIsRead()
    {
        LabelCatalog.PrintTypeFor("Message").Key.Should().Be(PrintTypeCatalog.MiniLabelsKey);
    }

    [Fact]
    public void PrintTypeFor_ShouldReturnTheNormalLabelsType_WhenTheBigLabelsAreRead()
    {
        LabelCatalog.PrintTypeFor("Receiving").Key.Should().Be(PrintTypeCatalog.NormalLabelsKey);
        LabelCatalog.PrintTypeFor("Master").Key.Should().Be(PrintTypeCatalog.NormalLabelsKey);
        LabelCatalog.PrintTypeFor("Dunnage").Key.Should().Be(PrintTypeCatalog.NormalLabelsKey);
        LabelCatalog.PrintTypeFor("Volvo").Key.Should().Be(PrintTypeCatalog.NormalLabelsKey);
    }

    [Fact]
    public void Get_ShouldCarryTheReceivingLabelName_WhenTheReceivingLabelIsRead()
    {
        var receiving = LabelCatalog.Get("Receiving");

        receiving.LabelName.Should().Be("Expo - Receiving Label App ver 1.1");
        receiving.IsNativeReady.Should().BeTrue("the receiving label already prints from its template");
        receiving
            .OffersLabelViewFallback.Should()
            .BeFalse("the receiving label has no LABELVIEW fallback to keep");
    }

    [Fact]
    public void All_ShouldKeepALabelViewFallback_WhenALabelHasNoNativeLayoutYet()
    {
        // Until a layout lands and the owner signs it off, the fallback stays offered by name.
        LabelCatalog
            .All.Where(label => !label.IsNativeReady)
            .Should()
            .OnlyContain(label => label.OffersLabelViewFallback);
    }

    [Fact]
    public void All_ShouldMarkEveryLabelNative_WhenEveryLayoutHasLanded()
    {
        // US5 converted all six; only the owner's sign-off on paper can retire a fallback now.
        LabelCatalog.All.Should().OnlyContain(label => label.IsNativeReady);
    }

    [Fact]
    public void All_ShouldNameTheFallbackItStillOffers_WhenTheLabelIsNotSignedOff()
    {
        LabelCatalog
            .All.Where(label => label.OffersLabelViewFallback)
            .Should()
            .OnlyContain(label => !string.IsNullOrWhiteSpace(label.LabelName));
    }

    [Fact]
    public void Get_ShouldRecordWhatTheLayoutHadToAssume_WhenTheLabelCouldNotBeFullyDecoded()
    {
        LabelCatalog.Get("ReceivingMini").Assumptions.Should().NotBeEmpty();
        LabelCatalog.Get("Master").Assumptions.Should().NotBeEmpty();
        LabelCatalog.Get("Dunnage").Assumptions.Should().NotBeEmpty();
        LabelCatalog.Get("DunnageMini").Assumptions.Should().NotBeEmpty();
        LabelCatalog.Get("Volvo").Assumptions.Should().NotBeEmpty();
    }

    [Fact]
    public void Get_ShouldThrow_WhenTheLabelKeyIsUnknown()
    {
        var act = () => LabelCatalog.Get("no-such-label");

        act.Should().Throw<System.ArgumentException>();
    }
}
