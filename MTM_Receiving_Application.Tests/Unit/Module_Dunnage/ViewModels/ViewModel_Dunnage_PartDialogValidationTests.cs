using FluentAssertions;
using MTM_Receiving_Application.Module_Dunnage.ViewModels;

namespace MTM_Receiving_Application.Tests.Unit.Module_Dunnage.ViewModels;

public sealed class ViewModel_Dunnage_PartDialogValidationTests
{
    [Fact]
    public void ValidateForSubmit_ShouldFail_WhenWaitlistItemIsCheckedWithoutAName()
    {
        var validation = new ViewModel_Dunnage_PartDialogValidation();
        validation.Update("PART-A", 1, "Not Inventoried", waitlistItem: true, waitlistName: "   ");

        var isValid = validation.ValidateForSubmit();

        isValid.Should().BeFalse();
        validation.ValidationMessage.Should().Contain("Waitlist Name is required");
    }

    [Fact]
    public void ValidateForSubmit_ShouldPass_WhenWaitlistItemIsCheckedWithAName()
    {
        var validation = new ViewModel_Dunnage_PartDialogValidation();
        validation.Update(
            "PART-A",
            1,
            "Not Inventoried",
            waitlistItem: true,
            waitlistName: "Coil"
        );

        var isValid = validation.ValidateForSubmit();

        isValid.Should().BeTrue();
        validation.ValidationMessage.Should().BeEmpty();
    }
}
