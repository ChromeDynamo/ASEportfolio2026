using System.Numerics;

namespace StarChart3D;

/// <summary>
/// Precomputed per-star rendering metadata (light-year positions, resolved spectral RGB colours,
/// and intrinsic magnitude weights) built once per dataset load to eliminate per-frame string parsing
/// and LINQ iterator allocations during 60 FPS rendering.
/// </summary>
public sealed class StarRenderCache
{
    private Entry[] _allEntries = [];
    private Entry[] _properEntries = [];

    /// <summary>
    /// Represents a cache entry for fast zero-allocation 3D projection.
    /// </summary>
    public readonly record struct Entry(
        Star Star,
        Vector3 PositionLy,
        Color BaseColor,
        float IntrinsicRadius,
        float AbsMagAlphaBias,
        float LabelBasePriority);

    /// <summary>
    /// Rebuilds the precomputed arrays from the supplied <see cref="StarCollection"/>.
    /// </summary>
    public void Rebuild(StarCollection? collection)
    {
        if (collection is null || collection.Count == 0)
        {
            _allEntries = [];
            _properEntries = [];
            return;
        }

        IReadOnlyList<Star> stars = collection.Stars;
        var all = new Entry[stars.Count];
        var proper = new List<Entry>(collection.ProperNamedCount);

        for (int i = 0; i < stars.Count; i++)
        {
            Star s = stars[i];
            Color baseColor = SpectralColorMapper.GetBaseColor(s);
            float intrinsic = Math.Clamp(3.2f - (float)s.AbsoluteMagnitude * 0.16f, 1.0f, 5.0f);
            float absMagBias = (float)s.AbsoluteMagnitude * 5f;
            float basePriority = (s.Id == 0 ? 100_000f : (s.HasProperName ? 10_000f : 0f))
                                 - (float)s.AbsoluteMagnitude * 2.5f;

            var entry = new Entry(
                s,
                s.PositionLightYears,
                baseColor,
                intrinsic,
                absMagBias,
                basePriority);

            all[i] = entry;
            if (s.HasProperName)
            {
                proper.Add(entry);
            }
        }

        _allEntries = all;
        _properEntries = proper.ToArray();
    }

    /// <summary>
    /// Returns the precomputed contiguous span of entries matching the active proper-name filter.
    /// </summary>
    public ReadOnlySpan<Entry> GetEntries(bool properNamesOnly) =>
        properNamesOnly ? _properEntries : _allEntries;
}
