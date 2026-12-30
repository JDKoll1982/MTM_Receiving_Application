using System;
using System.Collections.Generic;
using System.Linq;
using MTM_Receiving_Application.Module_Core.Models.Core;
using MTM_Receiving_Application.Module_Reconciliation.Contracts;
using MTM_Receiving_Application.Module_Reconciliation.Models;

namespace MTM_Receiving_Application.Module_Reconciliation.Services;

/// <summary>
/// Binds rows to destination buckets deterministically. The saved-location pass
/// runs before the general pass so a row already sitting in a legitimate
/// destination is never moved off it (FR-029, decision D-03). Arithmetic is exact
/// <see cref="decimal"/>, there is no tolerance, and unit of measure is never
/// consulted (FR-026, FR-028).
/// </summary>
public sealed class Service_ReconciliationAllocator : IService_ReconciliationAllocator
{
    private const int MaxExactSearchNodes = 250_000;

    /// <inheritdoc />
    public Model_Dao_Result<IReadOnlyList<Model_ReconciliationAllocation>> Allocate(
        IReadOnlyList<Model_ReconciliationRow> rows,
        IReadOnlyList<Model_ReconciliationDestinationBucket> buckets
    )
    {
        ArgumentNullException.ThrowIfNull(rows);
        ArgumentNullException.ThrowIfNull(buckets);

        List<Model_ReconciliationRow> orderedRows = rows
            .Where(row => row.Quantity > 0)
            .OrderByDescending(row => row.Quantity)
            .ThenBy(row => row.LoadNumber ?? int.MaxValue)
            .ThenBy(row => row.LoadId ?? Guid.Empty)
            .ToList();

        List<Model_ReconciliationDestinationBucket> allocatable = buckets
            .Where(bucket => bucket.RanNegative is false && bucket.RemainingQuantity > 0m)
            .ToList();

        var allocations = new List<Model_ReconciliationAllocation>();
        var boundRows = new HashSet<Model_ReconciliationRow>();

        BindSavedLocations(orderedRows, allocatable, allocations, boundRows);

        List<Model_ReconciliationRow> remainingRows = orderedRows
            .Where(row => boundRows.Contains(row) is false)
            .ToList();
        List<Model_ReconciliationDestinationBucket> remainingBuckets = allocatable
            .Where(bucket => bucket.RemainingQuantity > 0m)
            .ToList();
        Dictionary<Model_ReconciliationRow, Model_ReconciliationDestinationBucket>? exactAssignments =
            TryFindExactAssignment(remainingRows, remainingBuckets);

        if (exactAssignments is not null)
        {
            foreach (Model_ReconciliationRow row in remainingRows)
            {
                if (exactAssignments.TryGetValue(row, out Model_ReconciliationDestinationBucket? bucket))
                {
                    allocations.Add(Bind(row, bucket, boundBySavedLocation: false));
                }
            }

            return Model_Dao_Result_Factory.Success<IReadOnlyList<Model_ReconciliationAllocation>>(
                allocations
            );
        }

        foreach (Model_ReconciliationRow row in remainingRows)
        {
            Model_ReconciliationDestinationBucket? bucket = ChooseBucket(row, allocatable);

            if (bucket is null)
            {
                continue;
            }

            allocations.Add(Bind(row, bucket, boundBySavedLocation: false));
        }

        return Model_Dao_Result_Factory.Success<IReadOnlyList<Model_ReconciliationAllocation>>(
            allocations
        );
    }

    private static Dictionary<
        Model_ReconciliationRow,
        Model_ReconciliationDestinationBucket
    >? TryFindExactAssignment(
        IReadOnlyList<Model_ReconciliationRow> rows,
        IReadOnlyList<Model_ReconciliationDestinationBucket> buckets
    )
    {
        var assignments = new Dictionary<
            Model_ReconciliationRow,
            Model_ReconciliationDestinationBucket
        >();

        if (buckets.Count == 0)
        {
            return assignments;
        }

        if (rows.Count == 0)
        {
            return null;
        }

        var remaining = new long[buckets.Count];
        long totalRemaining = 0;

        for (int index = 0; index < buckets.Count; index++)
        {
            decimal quantity = buckets[index].RemainingQuantity;

            if (quantity != decimal.Truncate(quantity) || quantity > long.MaxValue)
            {
                return null;
            }

            remaining[index] = (long)quantity;
            totalRemaining += remaining[index];
        }

        if (totalRemaining == 0)
        {
            return assignments;
        }

        var suffix = new long[rows.Count + 1];
        for (int index = rows.Count - 1; index >= 0; index--)
        {
            suffix[index] = suffix[index + 1] + rows[index].Quantity;
        }

        if (suffix[0] < totalRemaining)
        {
            return null;
        }

        var search = new ExactAssignmentSearch(rows, buckets, remaining, suffix);
        return search.Find(totalRemaining) ? search.Assignments : null;
    }

    private sealed class ExactAssignmentSearch
    {
        private readonly IReadOnlyList<Model_ReconciliationRow> _rows;
        private readonly IReadOnlyList<Model_ReconciliationDestinationBucket> _buckets;
        private readonly long[] _remaining;
        private readonly long[] _suffix;
        private readonly HashSet<(int Index, string Capacities)> _failedStates = new();
        private int _nodesLeft = MaxExactSearchNodes;

        public ExactAssignmentSearch(
            IReadOnlyList<Model_ReconciliationRow> rows,
            IReadOnlyList<Model_ReconciliationDestinationBucket> buckets,
            long[] remaining,
            long[] suffix
        )
        {
            _rows = rows;
            _buckets = buckets;
            _remaining = remaining;
            _suffix = suffix;
        }

        public Dictionary<Model_ReconciliationRow, Model_ReconciliationDestinationBucket> Assignments { get; } =
            new();

        public bool Find(long totalRemaining) => Search(0, totalRemaining);

        private bool Search(int rowIndex, long totalRemaining)
        {
            if (totalRemaining == 0)
            {
                return true;
            }

            if (rowIndex >= _rows.Count || _suffix[rowIndex] < totalRemaining)
            {
                return false;
            }

            if (_nodesLeft-- <= 0)
            {
                return false;
            }

            string capacitiesKey = string.Join(
                ",",
                _remaining.Where(capacity => capacity > 0).Order()
            );
            var stateKey = (rowIndex, capacitiesKey);

            if (_failedStates.Contains(stateKey))
            {
                return false;
            }

            Model_ReconciliationRow row = _rows[rowIndex];
            var triedCapacities = new HashSet<long>();

            foreach (int bucketIndex in CandidateBuckets(row.Quantity))
            {
                if (triedCapacities.Add(_remaining[bucketIndex]) is false)
                {
                    continue;
                }

                _remaining[bucketIndex] -= row.Quantity;
                Assignments[row] = _buckets[bucketIndex];

                if (Search(rowIndex + 1, totalRemaining - row.Quantity))
                {
                    return true;
                }

                Assignments.Remove(row);
                _remaining[bucketIndex] += row.Quantity;

                if (_nodesLeft <= 0)
                {
                    break;
                }
            }

            if (
                _nodesLeft > 0
                && _suffix[rowIndex + 1] >= totalRemaining
                && Search(rowIndex + 1, totalRemaining)
            )
            {
                return true;
            }

            _failedStates.Add(stateKey);
            return false;
        }

        private IEnumerable<int> CandidateBuckets(int quantity) =>
            Enumerable
                .Range(0, _remaining.Length)
                .Where(index => _remaining[index] >= quantity)
                .OrderBy(index => _remaining[index] == quantity ? 0 : 1)
                .ThenBy(index => _remaining[index])
                .ThenByDescending(index => _buckets[index].LatestMovementAt)
                .ThenBy(index => _buckets[index].LocationId, StringComparer.OrdinalIgnoreCase);
    }

    private static void BindSavedLocations(
        IReadOnlyList<Model_ReconciliationRow> orderedRows,
        IReadOnlyList<Model_ReconciliationDestinationBucket> allocatable,
        List<Model_ReconciliationAllocation> allocations,
        HashSet<Model_ReconciliationRow> boundRows
    )
    {
        foreach (Model_ReconciliationRow row in orderedRows)
        {
            Model_ReconciliationDestinationBucket? bucket = allocatable
                .Where(candidate =>
                    Helper_ReconciliationCanonical.LocationsEqual(
                        candidate.LocationId,
                        row.SavedLocation
                    )
                    && candidate.RemainingQuantity >= row.Quantity
                )
                .OrderBy(candidate => candidate.RemainingQuantity - row.Quantity)
                .ThenByDescending(candidate => candidate.LatestMovementAt)
                .ThenBy(candidate => candidate.LocationId, StringComparer.OrdinalIgnoreCase)
                .FirstOrDefault();

            if (bucket is null)
            {
                continue;
            }

            allocations.Add(Bind(row, bucket, boundBySavedLocation: true));
            boundRows.Add(row);
        }
    }

    private static Model_ReconciliationDestinationBucket? ChooseBucket(
        Model_ReconciliationRow row,
        IReadOnlyList<Model_ReconciliationDestinationBucket> allocatable
    )
    {
        Model_ReconciliationDestinationBucket? exactFit = allocatable
            .Where(candidate => candidate.RemainingQuantity == row.Quantity)
            .OrderByDescending(candidate => candidate.LatestMovementAt)
            .ThenBy(candidate => candidate.LocationId, StringComparer.OrdinalIgnoreCase)
            .FirstOrDefault();

        if (exactFit is not null)
        {
            return exactFit;
        }

        return allocatable
            .Where(candidate => candidate.RemainingQuantity > row.Quantity)
            .OrderBy(candidate => candidate.RemainingQuantity)
            .ThenByDescending(candidate => candidate.LatestMovementAt)
            .ThenBy(candidate => candidate.LocationId, StringComparer.OrdinalIgnoreCase)
            .FirstOrDefault();
    }

    private static Model_ReconciliationAllocation Bind(
        Model_ReconciliationRow row,
        Model_ReconciliationDestinationBucket bucket,
        bool boundBySavedLocation
    )
    {
        bool matchedExactly = bucket.RemainingQuantity == row.Quantity;

        bucket.Bind(row.Quantity);

        return new Model_ReconciliationAllocation
        {
            Row = row,
            Bucket = bucket,
            Quantity = row.Quantity,
            MatchedExactly = matchedExactly,
            BoundBySavedLocation = boundBySavedLocation,
        };
    }
}
