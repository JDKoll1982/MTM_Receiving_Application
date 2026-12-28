using FluentAssertions;
using MTM_Receiving_Application.Module_LabelPrinting.Models;
using Xunit;

namespace MTM_Receiving_Application.Tests.Unit.Module_LabelPrinting.Models;

public sealed class Model_PrintLabelsItemTests
{
    [Fact]
    public void ArtworkUri_ShouldMapToPackagedArtworkPath_WhenConstructed()
    {
        var item = new Model_PrintLabelsItem("rack-label", "Rack Label");

        item.ArtworkUri.Should().Be("ms-appx:///Assets/Icons/PrintLabels/rack-label.png");
    }

    [Fact]
    public void ContentOpacity_ShouldDimAndRestore_WhenIsEnabledChanges()
    {
        var item = new Model_PrintLabelsItem("rack-label", "Rack Label");

        item.ContentOpacity.Should().Be(1.0);

        item.IsEnabled = false;
        item.ContentOpacity.Should().Be(0.45);

        item.IsEnabled = true;
        item.ContentOpacity.Should().Be(1.0);
    }
}
