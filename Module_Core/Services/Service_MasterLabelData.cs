using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using MTM_Receiving_Application.Module_Core.Contracts.Services;
using MTM_Receiving_Application.Module_Core.Models.Core;
using MTM_Receiving_Application.Module_Core.Models.Master;

namespace MTM_Receiving_Application.Module_Core.Services;

/// <summary>
/// Shared master label service used by Receiving, Dunnage and Volvo. It never throws: a failure is
/// logged and returned as a failed <see cref="Model_Dao_Result"/>.
/// </summary>
public class Service_MasterLabelData : IService_MasterLabelData
{
    private readonly IDao_MasterLabelData _dao;
    private readonly IService_LoggingUtility _logger;

    public Service_MasterLabelData(IDao_MasterLabelData dao, IService_LoggingUtility logger)
    {
        _dao = dao ?? throw new ArgumentNullException(nameof(dao));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public async Task<Model_Dao_Result> SaveAsync(
        string module,
        IReadOnlyList<Model_MasterLabel> labels
    )
    {
        try
        {
            if (labels is null || labels.Count == 0)
            {
                return Model_Dao_Result_Factory.Success();
            }

            var result = await _dao.InsertManyAsync(labels);
            if (!result.IsSuccess)
            {
                _logger.LogError(
                    $"Failed to save {labels.Count} master label(s) for {module}: {result.ErrorMessage}"
                );
                return Model_Dao_Result_Factory.Failure(result.ErrorMessage, result.Exception);
            }

            _logger.LogInfo($"Saved {labels.Count} master label(s) for {module}");
            return Model_Dao_Result_Factory.Success(result.Data);
        }
        catch (Exception ex)
        {
            _logger.LogError($"Failed to save master labels for {module}", ex);
            return Model_Dao_Result_Factory.Failure(ex.Message, ex);
        }
    }

    public async Task<Model_Dao_Result<List<Model_MasterLabel>>> GetByOperatorAsync(
        string module,
        int operatorEmployeeNumber
    )
    {
        try
        {
            var result = await _dao.GetByOperatorAsync(module, operatorEmployeeNumber);
            if (!result.IsSuccess)
            {
                _logger.LogError(
                    $"Failed to read master labels for {module} and operator {operatorEmployeeNumber}: {result.ErrorMessage}"
                );
            }

            return result;
        }
        catch (Exception ex)
        {
            _logger.LogError(
                $"Failed to read master labels for {module} and operator {operatorEmployeeNumber}",
                ex
            );
            return Model_Dao_Result_Factory.Failure<List<Model_MasterLabel>>(ex.Message, ex);
        }
    }

    public async Task<Model_Dao_Result> ClearAsync(
        string module,
        int employeeNumber,
        bool clearAll
    )
    {
        try
        {
            var result = await _dao.ClearByOperatorAsync(module, employeeNumber, clearAll);
            if (!result.IsSuccess)
            {
                _logger.LogError(
                    $"Failed to clear master labels for {module} (clear all: {clearAll}): {result.ErrorMessage}"
                );
                return Model_Dao_Result_Factory.Failure(result.ErrorMessage, result.Exception);
            }

            _logger.LogInfo(
                $"Cleared {result.Data} master label(s) for {module} (clear all: {clearAll})"
            );
            return Model_Dao_Result_Factory.Success(result.Data);
        }
        catch (Exception ex)
        {
            _logger.LogError($"Failed to clear master labels for {module}", ex);
            return Model_Dao_Result_Factory.Failure(ex.Message, ex);
        }
    }
}
