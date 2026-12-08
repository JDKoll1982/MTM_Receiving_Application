using System.Threading.Tasks;
using MTM_Receiving_Application.Module_Core.Models.Core;

namespace MTM_Receiving_Application.Module_Core.Contracts.Services;

public interface IService_LabelViewLauncher
{
    string DefaultExecutablePath { get; }

    bool IsExecutablePathValid(string executablePath);

    bool IsLabelFilePathValid(string labelFilePath);

    Task<string?> ResolveExecutablePathAsync();

    /// <summary>
    /// Starts LabelView with the label file.
    /// </summary>
    /// <param name="labelFilePath">The label to open.</param>
    Task<Model_Dao_Result> LaunchLabelAsync(string labelFilePath);

    /// <summary>
    /// Opens a label the way the side-panel label buttons do. LabelView keeps one window and one
    /// visible label, so the shell raises that window and switches to the requested label; opening
    /// the same label again simply brings it back.
    /// </summary>
    /// <param name="labelFilePath">The label to open.</param>
    Task<Model_Dao_Result> LaunchOrFocusLabelAsync(string labelFilePath);

    Task<Model_Dao_Result> OpenFolderForPathAsync(string? configuredPath);
}
