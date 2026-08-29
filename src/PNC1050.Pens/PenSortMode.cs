namespace PNC1050.Pens;

/// <summary>
/// How geometry is ordered before CAMM-GL encoding to minimize physical pen changes.
/// </summary>
public enum PenSortMode
{
    /// <summary>Keep drawing/plot order (pen changes may interleave).</summary>
    None = 0,

    /// <summary>Group by pen number ascending: all pen 1, then 2, … then 8.</summary>
    ByNumber = 1,

    /// <summary>
    /// Group by pen, ordered by descending total stroke length
    /// (longest pen group first — often the majority of the sheet).
    /// </summary>
    ByTotalLength = 2
}
