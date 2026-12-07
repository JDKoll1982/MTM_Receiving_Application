using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using MTM_Receiving_Application.Module_Core.Models.Master;
using MTM_Receiving_Application.Module_Shared.ViewModels;

namespace MTM_Receiving_Application.Module_Shared.Views;

/// <summary>
/// The one shared master label dialog. It hosts the window and hands every decision to
/// <see cref="ViewModel_Shared_MasterLabelDialog"/>; this code-behind holds nothing but the
/// host methods. The dialog surface lives in a ContentTemplate whose x:Bind runs against the
/// view model assigned to <see cref="Content"/>.
/// </summary>
public sealed partial class View_Shared_MasterLabelDialog : DevWinUI.WindowedContentDialog
{
    public ViewModel_Shared_MasterLabelDialog ViewModel { get; }

    public View_Shared_MasterLabelDialog(ViewModel_Shared_MasterLabelDialog viewModel)
    {
        ViewModel = viewModel ?? throw new ArgumentNullException(nameof(viewModel));
        InitializeComponent();
        Content = viewModel;
    }

    public async Task InitializeAsync(
        string module,
        int operatorEmployeeNumber,
        string operatorName,
        IReadOnlyList<Model_MasterLabelSourceRow> rows,
        string masterLabelPath
    )
    {
        await ViewModel.InitializeAsync(
            module,
            operatorEmployeeNumber,
            operatorName,
            rows,
            masterLabelPath
        );
    }

    public async Task ShowAsync(
        string module,
        int operatorEmployeeNumber,
        string operatorName,
        IReadOnlyList<Model_MasterLabelSourceRow> rows,
        string masterLabelPath
    )
    {
        await InitializeAsync(module, operatorEmployeeNumber, operatorName, rows, masterLabelPath);
        await base.ShowAsync();
    }
}
