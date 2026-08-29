namespace PNC1050.Pens;

using PNC1050.Core;
using PNC1050.Geometry;

/// <summary>
/// Pipeline step: regroup vector entities by physical pen so CAMM-GL emits
/// all pen-1 work, then pen-2, etc. — one operator pen change per pen.
/// </summary>
public static class PenSorter
{
    /// <summary>
    /// Returns a new document with entities grouped by pen according to <paramref name="mode"/>.
    /// Within each pen group, original relative order is preserved (stable).
    /// </summary>
    public static VectorDocument Sort(VectorDocument source, PenSortMode mode)
    {
        if (mode == PenSortMode.None || source.Count == 0)
            return CloneMetadata(source, source.Entities);

        var groups = source.Entities
            .Select((entity, index) => (entity, index))
            .GroupBy(x => NormalizePen(x.entity.PenNumber))
            .ToList();

        IEnumerable<IGrouping<int, (GeometryEntity entity, int index)>> orderedGroups = mode switch
        {
            PenSortMode.ByNumber => groups.OrderBy(g => g.Key),
            PenSortMode.ByTotalLength => groups
                .OrderByDescending(g => g.Sum(x => EntityPathLength.EstimateMm(x.entity)))
                .ThenBy(g => g.Key),
            _ => groups.OrderBy(g => g.Key)
        };

        var sorted = new List<GeometryEntity>();
        foreach (var group in orderedGroups)
        {
            // Stable within-group order
            foreach (var item in group.OrderBy(x => x.index))
                sorted.Add(item.entity);
        }

        return CloneMetadata(source, sorted);
    }

    /// <summary>Summary of pen groups after sorting (for logging / diagnostics).</summary>
    public static IReadOnlyList<PenGroupSummary> Summarize(VectorDocument document)
    {
        return document.Entities
            .GroupBy(e => NormalizePen(e.PenNumber))
            .OrderBy(g => g.Key)
            .Select(g => new PenGroupSummary(
                g.Key,
                g.Count(),
                g.Sum(EntityPathLength.EstimateMm)))
            .ToList();
    }

    private static int NormalizePen(int penNumber) =>
        Math.Clamp(penNumber, DeviceConstants.MinPenNumber, DeviceConstants.MaxPenNumber);

    private static VectorDocument CloneMetadata(VectorDocument source, IEnumerable<GeometryEntity> entities)
    {
        var doc = new VectorDocument
        {
            SourceFileName = source.SourceFileName,
            LayoutName = source.LayoutName
        };
        doc.AddRange(entities);
        return doc;
    }
}

public readonly record struct PenGroupSummary(int PenNumber, int EntityCount, double TotalLengthMm);
