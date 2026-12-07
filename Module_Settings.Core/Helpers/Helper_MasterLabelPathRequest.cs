using MTM_Receiving_Application.Module_Settings.Core.Models;

namespace MTM_Receiving_Application.Module_Settings.Core.Helpers;

/// <summary>
/// Builds the label path lookup for each module's master label file. One place to change, so the
/// three modules cannot drift apart on a key.
/// </summary>
public static class Helper_MasterLabelPathRequest
{
    /// <summary>
    /// The footer button id is deliberately master-specific. The ordinary footer buttons
    /// ("receiving", "dunnage", "volvo") hold the normal Print Label file, and resolving that
    /// first would open the wrong label from the master dialog. No master footer button exists
    /// yet, so the first tier stays empty until one is added with this id.
    /// </summary>
    public static Model_LabelPathSource ForReceiving() =>
        Build(
            footerButtonId: "receiving-master",
            userCategory: "Receiving.UserLabels",
            systemCategory: "Receiving",
            systemKey: "Receiving.Labels.MasterReceivingLabelPath"
        );

    public static Model_LabelPathSource ForDunnage() =>
        Build(
            footerButtonId: "dunnage-master",
            userCategory: "Dunnage.UserLabels",
            systemCategory: "Dunnage",
            systemKey: "Dunnage.Labels.MasterDunnageLabelPath"
        );

    public static Model_LabelPathSource ForVolvo() =>
        Build(
            footerButtonId: "volvo-master",
            userCategory: "Volvo.UserLabels",
            systemCategory: "Volvo",
            systemKey: "Volvo.Labels.MasterVolvoLabelPath"
        );

    private const string MasterUserKey = "MasterLabelPath";

    private static Model_LabelPathSource Build(
        string footerButtonId,
        string userCategory,
        string systemCategory,
        string systemKey
    ) =>
        new()
        {
            ButtonId = footerButtonId,
            UserCategory = userCategory,
            UserKey = MasterUserKey,
            SystemCategory = systemCategory,
            SystemKey = systemKey,
        };
}
