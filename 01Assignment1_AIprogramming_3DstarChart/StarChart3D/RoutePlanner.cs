namespace StarChart3D;

/// <summary>
/// Represents a multi-hop interstellar jump route planned between two stars.
/// </summary>
/// <param name="Waypoints">Ordered sequence of stars from origin (index 0) to destination.</param>
/// <param name="TotalDistanceLightYears">Cumulative jump distance along all legs in light-years.</param>
/// <param name="MaxJumpRangeLightYears">Jump range constraint used to compute the route.</param>
public sealed record PlannedRouteResult(
    IReadOnlyList<Star> Waypoints,
    double TotalDistanceLightYears,
    double MaxJumpRangeLightYears)
{
    /// <summary>
    /// Gets the number of hyperspace/interstellar jumps required (waypoints minus one).
    /// </summary>
    public int HopCount => Math.Max(0, Waypoints.Count - 1);
}

/// <summary>
/// Computes optimal multi-hop star-to-star routes under a maximum single-jump range
/// using A* search accelerated by a 3D spatial hash grid.
/// </summary>
public static class RoutePlanner
{
    private const double HopTiebreakerCostLightYears = 0.05;

    /// <summary>
    /// Finds a shortest multi-hop route from <paramref name="origin"/> to <paramref name="destination"/>
    /// where every leg has Euclidean length &lt;= <paramref name="maxJumpRangeLightYears"/>.
    /// </summary>
    /// <param name="stars">Candidate stars available as waypoints.</param>
    /// <param name="origin">Starting star.</param>
    /// <param name="destination">Target star.</param>
    /// <param name="maxJumpRangeLightYears">Maximum single-hop distance in light-years.</param>
    /// <returns>The optimal <see cref="PlannedRouteResult"/>, or <c>null</c> if unreachable within range.</returns>
    public static PlannedRouteResult? FindRoute(
        IEnumerable<Star> stars,
        Star origin,
        Star destination,
        double maxJumpRangeLightYears)
    {
        ArgumentNullException.ThrowIfNull(stars);
        ArgumentNullException.ThrowIfNull(origin);
        ArgumentNullException.ThrowIfNull(destination);

        if (maxJumpRangeLightYears <= 0)
        {
            return null;
        }

        if (origin.Id == destination.Id)
        {
            return new PlannedRouteResult([origin], 0.0, maxJumpRangeLightYears);
        }

        List<Star> nodes = stars.ToList();
        if (!nodes.Any(s => s.Id == origin.Id))
        {
            nodes.Add(origin);
        }
        if (!nodes.Any(s => s.Id == destination.Id))
        {
            nodes.Add(destination);
        }

        int n = nodes.Count;
        var indexById = new Dictionary<int, int>(n);
        var coords = new (double X, double Y, double Z)[n];

        for (int i = 0; i < n; i++)
        {
            indexById[nodes[i].Id] = i;
            coords[i] = (
                nodes[i].X * Star.ParsecsToLightYears,
                nodes[i].Y * Star.ParsecsToLightYears,
                nodes[i].Z * Star.ParsecsToLightYears);
        }

        int startIdx = indexById[origin.Id];
        int goalIdx = indexById[destination.Id];

        // Spatial hash grid with cell size = maxJumpRangeLightYears so neighbor lookup checks only 27 cells.
        double cellSize = maxJumpRangeLightYears;
        var grid = new Dictionary<(int Cx, int Cy, int Cz), List<int>>(n);
        for (int i = 0; i < n; i++)
        {
            (int cx, int cy, int cz) cell = GetCell(coords[i], cellSize);
            if (!grid.TryGetValue(cell, out List<int>? bucket))
            {
                bucket = [];
                grid[cell] = bucket;
            }
            bucket.Add(i);
        }

        double maxRangeSq = maxJumpRangeLightYears * maxJumpRangeLightYears;
        var gScore = new double[n];
        var realDist = new double[n];
        var parent = new int[n];
        var closed = new bool[n];
        Array.Fill(gScore, double.PositiveInfinity);
        Array.Fill(parent, -1);

        gScore[startIdx] = 0.0;
        realDist[startIdx] = 0.0;

        var open = new PriorityQueue<int, double>();
        open.Enqueue(startIdx, Distance(coords[startIdx], coords[goalIdx]));

        while (open.TryDequeue(out int current, out _))
        {
            if (current == goalIdx)
            {
                var path = new List<Star>();
                for (int trace = goalIdx; trace != -1; trace = parent[trace])
                {
                    path.Add(nodes[trace]);
                }
                path.Reverse();
                return new PlannedRouteResult(path, realDist[goalIdx], maxJumpRangeLightYears);
            }

            if (closed[current])
            {
                continue;
            }
            closed[current] = true;

            (int cx, int cy, int cz) baseCell = GetCell(coords[current], cellSize);

            for (int dx = -1; dx <= 1; dx++)
            for (int dy = -1; dy <= 1; dy++)
            for (int dz = -1; dz <= 1; dz++)
            {
                if (!grid.TryGetValue((baseCell.cx + dx, baseCell.cy + dy, baseCell.cz + dz), out List<int>? neighbors))
                {
                    continue;
                }

                foreach (int next in neighbors)
                {
                    if (closed[next])
                    {
                        continue;
                    }

                    double distSq = DistanceSquared(coords[current], coords[next]);
                    if (distSq > maxRangeSq)
                    {
                        continue;
                    }

                    double legDist = Math.Sqrt(distSq);
                    double tentativeG = gScore[current] + legDist + HopTiebreakerCostLightYears;

                    if (tentativeG < gScore[next])
                    {
                        parent[next] = current;
                        gScore[next] = tentativeG;
                        realDist[next] = realDist[current] + legDist;
                        double f = tentativeG + Distance(coords[next], coords[goalIdx]);
                        open.Enqueue(next, f);
                    }
                }
            }
        }

        return null;
    }

    private static (int Cx, int Cy, int Cz) GetCell((double X, double Y, double Z) p, double cellSize) =>
        ((int)Math.Floor(p.X / cellSize), (int)Math.Floor(p.Y / cellSize), (int)Math.Floor(p.Z / cellSize));

    private static double DistanceSquared((double X, double Y, double Z) a, (double X, double Y, double Z) b)
    {
        double dx = b.X - a.X;
        double dy = b.Y - a.Y;
        double dz = b.Z - a.Z;
        return dx * dx + dy * dy + dz * dz;
    }

    private static double Distance((double X, double Y, double Z) a, (double X, double Y, double Z) b) =>
        Math.Sqrt(DistanceSquared(a, b));

    /// <summary>
    /// Returns a new <see cref="PlannedRouteResult"/> with its waypoint order reversed.
    /// </summary>
    public static PlannedRouteResult Reverse(PlannedRouteResult route)
    {
        ArgumentNullException.ThrowIfNull(route);
        List<Star> reversed = route.Waypoints.Reverse().ToList();
        return new PlannedRouteResult(reversed, route.TotalDistanceLightYears, route.MaxJumpRangeLightYears);
    }

    /// <summary>
    /// Finds the closest leg on <paramref name="waypoints"/> to <paramref name="positionLightYears"/>
    /// and returns the next waypoint index if within <paramref name="captureRadiusLightYears"/>.
    /// </summary>
    public static bool TryFindContactWaypoint(
        IReadOnlyList<Star> waypoints,
        System.Numerics.Vector3 positionLightYears,
        float captureRadiusLightYears,
        out int nextWaypointIndex,
        out float distanceToRouteLightYears)
    {
        nextWaypointIndex = -1;
        distanceToRouteLightYears = float.MaxValue;

        if (waypoints is null || waypoints.Count < 2 || captureRadiusLightYears <= 0f)
        {
            return false;
        }

        float bestDistSq = float.MaxValue;
        int bestSegmentIndex = -1;
        float bestSegmentT = 0f;

        for (int i = 0; i < waypoints.Count - 1; i++)
        {
            System.Numerics.Vector3 a = waypoints[i].PositionLightYears;
            System.Numerics.Vector3 b = waypoints[i + 1].PositionLightYears;
            float distSq = DistancePointToSegmentSquared(positionLightYears, a, b, out float t);
            if (distSq < bestDistSq)
            {
                bestDistSq = distSq;
                bestSegmentIndex = i;
                bestSegmentT = t;
            }
        }

        distanceToRouteLightYears = MathF.Sqrt(bestDistSq);
        if (bestSegmentIndex < 0 || distanceToRouteLightYears > captureRadiusLightYears)
        {
            return false;
        }

        nextWaypointIndex = bestSegmentT > 0.92f && bestSegmentIndex + 2 < waypoints.Count
            ? bestSegmentIndex + 2
            : bestSegmentIndex + 1;
        return true;
    }

    private static float DistancePointToSegmentSquared(
        System.Numerics.Vector3 p,
        System.Numerics.Vector3 a,
        System.Numerics.Vector3 b,
        out float t)
    {
        System.Numerics.Vector3 ab = b - a;
        float lenSq = ab.LengthSquared();
        if (lenSq < 1e-6f)
        {
            t = 0f;
            return System.Numerics.Vector3.DistanceSquared(p, a);
        }

        t = Math.Clamp(System.Numerics.Vector3.Dot(p - a, ab) / lenSq, 0f, 1f);
        System.Numerics.Vector3 closest = a + ab * t;
        return System.Numerics.Vector3.DistanceSquared(p, closest);
    }
}
