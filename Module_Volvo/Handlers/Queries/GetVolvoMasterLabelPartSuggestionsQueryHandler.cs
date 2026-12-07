using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using MediatR;
using MTM_Receiving_Application.Module_Core.Models.Core;
using MTM_Receiving_Application.Module_Volvo.Data;
using MTM_Receiving_Application.Module_Volvo.Requests.Queries;

namespace MTM_Receiving_Application.Module_Volvo.Handlers.Queries;

/// <summary>
/// Reads the distinct Volvo part numbers for the master label dialog's date range.
/// </summary>
public class GetVolvoMasterLabelPartSuggestionsQueryHandler
    : IRequestHandler<GetVolvoMasterLabelPartSuggestionsQuery, Model_Dao_Result<List<string>>>
{
    private readonly IDao_VolvoGeneratedLabelData _generatedLabelDataDao;

    public GetVolvoMasterLabelPartSuggestionsQueryHandler(
        IDao_VolvoGeneratedLabelData generatedLabelDataDao
    )
    {
        _generatedLabelDataDao =
            generatedLabelDataDao ?? throw new ArgumentNullException(nameof(generatedLabelDataDao));
    }

    public async Task<Model_Dao_Result<List<string>>> Handle(
        GetVolvoMasterLabelPartSuggestionsQuery request,
        CancellationToken cancellationToken
    )
    {
        return await _generatedLabelDataDao.GetMasterLabelPartSuggestionsAsync(
            request.From,
            request.To
        );
    }
}
