namespace StarChart3D;

/// <summary>
/// Represents a navigable route from a reference star to a nearby local star,
/// including Euclidean distance in light-years, equatorial bearing, and vertical path angle.
/// </summary>
/// <param name="Destination">The candidate destination star.</param>
/// <param name="DistanceLightYears">3D distance from the origin star in light-years.</param>
/// <param name="BearingDegrees">Horizontal azimuth angle in the equatorial XY plane (0° to 360°).</param>
/// <param name="PathDegrees">Vertical elevation/pitch angle relative to the equatorial XY plane (-90° to +90°).</param>
public sealed record LocalStarRoute(
    Star Destination,
    double DistanceLightYears,
    double BearingDegrees,
    double PathDegrees);

/// <summary>
/// Computes 3D interstellar navigation metrics (distance, bearing, and path inclination)
/// between stars in heliocentric equatorial coordinates.
/// </summary>
public static class NavigationMath
{
    private const double RadiansToDegrees = 180.0 / Math.PI;

    /// <summary>
    /// Calculates the 3D distance (light-years), equatorial bearing (degrees), and vertical path angle (degrees)
    /// from <paramref name="origin"/> to <paramref name="destination"/>.
    /// </summary>
    /// <param name="origin">Starting star system.</param>
    /// <param name="destination">Target star system.</param>
    /// <returns>A populated <see cref="LocalStarRoute"/>.</returns>
    public static LocalStarRoute CalculateRoute(Star origin, Star destination)
    {
        ArgumentNullException.ThrowIfNull(origin);
        ArgumentNullException.ThrowIfNull(destination);

        double dx = (destination.X - origin.X) * Star.ParsecsToLightYears;
        double dy = (destination.Y - origin.Y) * Star.ParsecsToLightYears;
        double dz = (destination.Z - origin.Z) * Star.ParsecsToLightYears;

        double planarDistance = Math.Sqrt(dx * dx + dy * dy);
        double distanceLy = Math.Sqrt(dx * dx + dy * dy + dz * dz);

        double bearing = planarDistance > 1e-9
            ? Math.Atan2(dy, dx) * RadiansToDegrees
            : 0.0;
        if (bearing < 0.0)
        {
            bearing += 360.0;
        }

        double path = distanceLy > 1e-9
            ? Math.Atan2(dz, planarDistance) * RadiansToDegrees
            : 0.0;

        return new LocalStarRoute(destination, distanceLy, bearing, path);
    }

    /// <summary>
    /// Computes the nearest <paramref name="count"/> navigable local star routes around <paramref name="origin"/>.
    /// </summary>
    /// <param name="collection">Loaded star catalogue.</param>
    /// <param name="origin">Current reference star.</param>
    /// <param name="count">Number of local stars to return (clamped to 1–25, default 8).</param>
    /// <param name="properNamesOnly">Whether to restrict candidates to stars with proper names.</param>
    /// <returns>Ordered list of local routes sorted by ascending distance.</returns>
    public static IReadOnlyList<LocalStarRoute> GetNearestRoutes(
        StarCollection collection,
        Star origin,
        int count = 8,
        bool properNamesOnly = false)
    {
        ArgumentNullException.ThrowIfNull(collection);
        ArgumentNullException.ThrowIfNull(origin);

        int clampedCount = Math.Clamp(count, 1, 25);

        return collection.GetStars(properNamesOnly)
            .Where(s => s.Id != origin.Id)
            .OrderBy(s =>
            {
                double dx = s.X - origin.X;
                double dy = s.Y - origin.Y;
                double dz = s.Z - origin.Z;
                return dx * dx + dy * dy + dz * dz;
            })
            .Take(clampedCount)
            .Select(s => CalculateRoute(origin, s))
            .ToList();
    }
}
