using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using MediatR;
using MTM_Receiving_Application.Module_Core.Models.Core;
using MTM_Receiving_Application.Module_Core.Models.Master;
using MTM_Receiving_Application.Module_Volvo.Data;
using MTM_Receiving_Application.Module_Volvo.Requests.Queries;

namespace MTM_Receiving_Application.Module_Volvo.Handlers.Queries;

/// <summary>
/// Reads archived Volvo generated label rows for the master label dialog's date range.
/// </summary>
public class GetVolvoMasterLabelHistoryQueryHandler
    : IRequestHandler<
        GetVolvoMasterLabelHistoryQuery,
        Model_Dao_Result<List<Model_MasterLabelSourceRow>>
    >
{
    private readonly IDao_VolvoGeneratedLabelData _generatedLabelDataDao;

    public GetVolvoMasterLabelHistoryQueryHandler(
        IDao_VolvoGeneratedLabelData generatedLabelDataDao
    )
    {
        _generatedLabelDataDao =
            generatedLabelDataDao ?? throw new ArgumentNullException(nameof(generatedLabelDataDao));
    }

    public async Task<Model_Dao_Result<List<Model_MasterLabelSourceRow>>> Handle(
        GetVolvoMasterLabelHistoryQuery request,
        CancellationToken cancellationToken
    )
    {
        return await _generatedLabelDataDao.GetMasterLabelHistoryAsync(
            request.From,
            request.To,
            request.PartId
        );
    }
}
