using FluentAssertions;
using MTM_Receiving_Application.Module_Settings.Core.Helpers;

namespace MTM_Receiving_Application.Tests.Unit.Module_Settings.Core.Helpers;

public sealed class Helper_MasterLabelPathRequestTests
{
    [Theory]
    [InlineData("receiving")]
    [InlineData("dunnage")]
    [InlineData("volvo")]
    public void ForModule_ShouldNotReuseTheOrdinaryFooterButton_WhenBuildingTheRequest(string ordinaryFooterId)
    {
        var requests = new[]
        {
            Helper_MasterLabelPathRequest.ForReceiving(),
            Helper_MasterLabelPathRequest.ForDunnage(),
            Helper_MasterLabelPathRequest.ForVolvo(),
        };

        requests.Should().OnlyContain(request => request.FooterButtonId != ordinaryFooterId);
    }

    [Fact]
    public void ForReceiving_ShouldCarryTheReceivingMasterKeys_WhenBuildingTheRequest()
    {
        var request = Helper_MasterLabelPathRequest.ForReceiving();

        request.Module.Should().Be("Receiving");
        request.FooterButtonId.Should().Be("receiving-master");
        request.UserCategory.Should().Be("Receiving.UserLabels");
        request.UserKey.Should().Be("MasterLabelPath");
        request.SystemKey.Should().Be("Receiving.Labels.MasterReceivingLabelPath");
    }

    [Fact]
    public void ForDunnage_ShouldCarryTheDunnageMasterKeys_WhenBuildingTheRequest()
    {
        var request = Helper_MasterLabelPathRequest.ForDunnage();

        request.Module.Should().Be("Dunnage");
        request.FooterButtonId.Should().Be("dunnage-master");
        request.UserCategory.Should().Be("Dunnage.UserLabels");
        request.UserKey.Should().Be("MasterLabelPath");
        request.SystemKey.Should().Be("Dunnage.Labels.MasterDunnageLabelPath");
    }

    [Fact]
    public void ForVolvo_ShouldCarryTheVolvoMasterKeys_WhenBuildingTheRequest()
    {
        var request = Helper_MasterLabelPathRequest.ForVolvo();

        request.Module.Should().Be("Volvo");
        request.FooterButtonId.Should().Be("volvo-master");
        request.UserCategory.Should().Be("Volvo.UserLabels");
        request.UserKey.Should().Be("MasterLabelPath");
        request.SystemKey.Should().Be("Volvo.Labels.MasterVolvoLabelPath");
    }
}
