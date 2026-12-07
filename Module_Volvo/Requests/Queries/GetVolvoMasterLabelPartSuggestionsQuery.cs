using System;
using System.Collections.Generic;
using MediatR;
using MTM_Receiving_Application.Module_Core.Models.Core;

namespace MTM_Receiving_Application.Module_Volvo.Requests.Queries;

/// <summary>
/// Returns the distinct Volvo part numbers held by the live queue and the archive for a date range,
/// so the master label dialog can suggest a part as the operator types.
/// </summary>
/// <param name="From">First day to include.</param>
/// <param name="To">Last day to include.</param>
public record GetVolvoMasterLabelPartSuggestionsQuery(DateOnly From, DateOnly To)
    : IRequest<Model_Dao_Result<List<string>>>;
