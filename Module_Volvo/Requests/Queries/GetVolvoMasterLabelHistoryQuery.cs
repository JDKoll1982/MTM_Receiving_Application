using System;
using System.Collections.Generic;
using MediatR;
using MTM_Receiving_Application.Module_Core.Models.Core;
using MTM_Receiving_Application.Module_Core.Models.Master;

namespace MTM_Receiving_Application.Module_Volvo.Requests.Queries;

/// <summary>
/// Returns archived Volvo generated label rows for the shared master label dialog.
/// </summary>
/// <param name="From">First day to include.</param>
/// <param name="To">Last day to include.</param>
/// <param name="PartId">Part number to narrow to, or null for every part.</param>
public record GetVolvoMasterLabelHistoryQuery(DateOnly From, DateOnly To, string? PartId)
    : IRequest<Model_Dao_Result<List<Model_MasterLabelSourceRow>>>;
