using System.Drawing;
using System.Numerics;
using System.Windows.Forms;
using StarChart3D;

/// <summary>
/// Automated verification suite covering Features 1 through 4 of <c>StarChart3D</c>.
/// </summary>
internal static class Program
{
    private static int _passed;
    private static int _failed;

    private static int Main()
    {
        Console.WriteLine("Running StarChart3D Automated Verification Suite...");
        Console.WriteLine();

        TestStarCollectionDatasets();
        TestCatalogueNameGeneration();
        TestSpectralColorMapping();
        TestCameraProjectionAndClamping();
        TestNavigationMathAndDustWrap();
        TestRoutePlannerMultiHop();
        TestSpaceshipFlightAndTelemetry();
        TestRenderCacheAndRouteContact();

        Console.WriteLine();
        Console.WriteLine($"Summary: {_passed} passed, {_failed} failed.");
        return _failed == 0 ? 0 : 1;
    }

    private static void TestStarCollectionDatasets()
    {
        IReadOnlyList<string> paths = StarCollection.GetAvailableDatasetPaths();
        AssertTrue(paths.Count >= 3, "At least 3 CSV datasets exist in Data directory.");

        var hyg = StarCollection.LoadDefault();
        AssertEqual(10306, hyg.Count, "hyg_stars.csv loads 10,306 stars.");
        AssertEqual(461, hyg.ProperNamedCount, "hyg_stars.csv has 461 proper-named stars.");
        AssertEqual(0, hyg.SkippedRowCount, "hyg_stars.csv has 0 skipped rows.");

        string smallPath = paths.First(p => Path.GetFileName(p).Equals("starchart.csv", StringComparison.OrdinalIgnoreCase));
        var small = new StarCollection(smallPath);
        AssertEqual(493, small.Count, "starchart.csv loads 493 valid stars.");
        AssertEqual(6, small.SkippedRowCount, "starchart.csv filters 6 unknown-parallax sentinel rows.");
    }

    private static void TestCatalogueNameGeneration()
    {
        var hyg = StarCollection.LoadDefault();
        Star? tauCeti = hyg.FindById(8087);
        Star? cyg61A = hyg.FindById(103879);
        Star? cyg61B = hyg.FindById(103883);

        AssertTrue(tauCeti is not null && !tauCeti.HasProperName, "Tau Ceti lacks proper name in HYG.");
        AssertEqual("Tau Cet", tauCeti?.DisplayName, "Tau Ceti resolves to 'Tau Cet'.");
        AssertEqual("61 Cyg", cyg61A?.DisplayName, "61 Cyg A resolves to '61 Cyg'.");
        AssertEqual("61 Cyg B", cyg61B?.DisplayName, "61 Cyg B disambiguates with component suffix.");
    }

    private static void TestSpectralColorMapping()
    {
        AssertEqual('G', SpectralColorMapper.ExtractPrimaryClass("G2V"), "G2V maps to G.");
        AssertEqual('M', SpectralColorMapper.ExtractPrimaryClass("sdM4"), "sdM4 subdwarf maps to M.");
        AssertEqual('M', SpectralColorMapper.ExtractPrimaryClass("dM5.5e"), "dM5.5e dwarf maps to M.");
        AssertEqual('D', SpectralColorMapper.ExtractPrimaryClass("DA2"), "DA2 white dwarf maps to D.");

        Color gColor = SpectralColorMapper.GetBaseColor(new Star { SpectralClass = "G2V" });
        Color mColor = SpectralColorMapper.GetBaseColor(new Star { SpectralClass = "sdM4" });
        AssertTrue(gColor.G > mColor.G, "G-type star has higher green channel (yellow) than M-type red dwarf.");
    }

    private static void TestCameraProjectionAndClamping()
    {
        var cam = new Camera3D();
        cam.Rotate(0f, 10f);
        AssertTrue(cam.Pitch <= 1.49f && cam.Pitch >= -1.49f, "Camera3D clamps pitch away from ±90° poles.");
        AssertTrue(!float.IsNaN(cam.Right.X), "Camera3D Right axis remains valid after extreme pitch input.");

        bool behindVisible = cam.TryProject(cam.EyePosition - cam.Forward * 5f, 1280, 800, out _, out _);
        AssertTrue(!behindVisible, "Points behind camera near plane are clipped.");
    }

    private static void TestNavigationMathAndDustWrap()
    {
        var hyg = StarCollection.LoadDefault();
        Star sol = hyg.FindById(0)!;
        Star proxima = hyg.FindById(70666)!;

        LocalStarRoute route = NavigationMath.CalculateRoute(sol, proxima);
        AssertNear(4.23, route.DistanceLightYears, 0.05, "Sol -> Proxima Centauri distance is ~4.23 ly.");
        AssertNear(217.4, route.BearingDegrees, 0.5, "Sol -> Proxima Centauri bearing is ~217.4°.");
        AssertNear(-62.7, route.PathDegrees, 0.5, "Sol -> Proxima Centauri path is ~-62.7°.");

        IReadOnlyList<LocalStarRoute> local8 = NavigationMath.GetNearestRoutes(hyg, sol, 8);
        AssertEqual(8, local8.Count, "GetNearestRoutes returns 8 local stars.");

        var dust = new SpaceDustField();
        dust.Update(0.016f, new Camera3D(), new Vector3(5000f, -5000f, 2500f));
        AssertTrue(true, "SpaceDustField handles large single-frame camera jumps without hanging.");
    }

    private static void TestRoutePlannerMultiHop()
    {
        var hyg = StarCollection.LoadDefault();
        Star sol = hyg.FindById(0)!;
        Star vega = hyg.FindByName("Vega")!;

        PlannedRouteResult? unreachable = RoutePlanner.FindRoute(hyg.Stars, sol, vega, 4.0);
        AssertTrue(unreachable is null, "Sol -> Vega is unreachable at 4 ly jump limit.");

        PlannedRouteResult? route = RoutePlanner.FindRoute(hyg.Stars, sol, vega, 10.0);
        AssertTrue(route is not null && route.HopCount >= 3, "Sol -> Vega at 10 ly limit finds multi-hop route.");
        AssertEqual(sol.Id, route!.Waypoints[0].Id, "Route starts at Sol.");
        AssertEqual(vega.Id, route.Waypoints[^1].Id, "Route ends at Vega.");
    }

    private static void TestSpaceshipFlightAndTelemetry()
    {
        var cam = new Camera3D();
        var ship = new SpaceshipFlightController();
        ship.Engage(cam);
        AssertTrue(ship.IsActive, "SpaceshipFlightController engages cleanly.");

        var keys = new HashSet<Keys> { Keys.W, Keys.Q, Keys.Space };
        Vector3 startPos = ship.Position;
        ship.Update(0.1f, keys, cam);
        AssertTrue(!float.IsNaN(ship.Orientation.X), "Quaternion flight attitude remains valid.");
        AssertTrue(Vector3.Distance(startPos, ship.Position) > 0f, "Ship advances forward under throttle/boost.");

        var hyg = StarCollection.LoadDefault();
        Star sol = hyg.FindById(0)!;
        AssertNear(1.0, StarTelemetry.EstimateLuminositySolar(sol.AbsoluteMagnitude), 0.1, "Sol luminosity ~1.0 L☉.");
        double? solTemp = StarTelemetry.EstimateTemperatureKelvin(sol.ColorIndex);
        AssertTrue(solTemp is > 5400 and < 6100, "Sol estimated temperature is ~5720 K.");
    }

    private static void TestRenderCacheAndRouteContact()
    {
        var hyg = StarCollection.LoadDefault();
        var cache = new StarRenderCache();
        cache.Rebuild(hyg);
        AssertEqual(10306, cache.GetEntries(false).Length, "StarRenderCache caches all 10,306 stars.");
        AssertEqual(461, cache.GetEntries(true).Length, "StarRenderCache filters 461 proper-named stars.");

        Star sol = hyg.FindById(0)!;
        Star vega = hyg.FindByName("Vega")!;
        PlannedRouteResult route = RoutePlanner.FindRoute(hyg.Stars, sol, vega, 10.0)!;
        Vector3 midpointOnLeg = Vector3.Lerp(route.Waypoints[0].PositionLightYears, route.Waypoints[1].PositionLightYears, 0.5f);

        bool contact = RoutePlanner.TryFindContactWaypoint(route.Waypoints, midpointOnLeg + new Vector3(0.5f, 0f, 0f), 2.5f, out int nextWp, out float distToLeg);
        AssertTrue(contact && nextWp == 1 && distToLeg < 1.0f, "RoutePlanner detects route contact within 2.5 ly and targets waypoint #1.");

        bool farMiss = RoutePlanner.TryFindContactWaypoint(route.Waypoints, midpointOnLeg + new Vector3(50f, 50f, 50f), 2.5f, out _, out _);
        AssertTrue(!farMiss, "RoutePlanner ignores spaceship positions outside capture radius.");

        float wrapped = StarFlightAnimator.WrapAngleRadians(3.1f - (-3.1f));
        AssertTrue(Math.Abs(wrapped) < 0.2f, "StarFlightAnimator wraps yaw delta across ±π along shortest arc.");

        var ship = new SpaceshipFlightController();
        ship.Engage(new Camera3D());
        ship.AdjustThrottle(0.5f);
        AssertNear(0.75, ship.Throttle, 0.01, "AdjustThrottle increases throttle cleanly.");
        ship.AdjustThrottle(5.0f);
        AssertNear(1.0, ship.Throttle, 0.001, "AdjustThrottle clamps maximum throttle at 1.0.");

        PlannedRouteResult reversed = RoutePlanner.Reverse(route);
        AssertEqual(vega.Id, reversed.Waypoints[0].Id, "Reversed route starts at previous destination (Vega).");
        AssertEqual(sol.Id, reversed.Waypoints[^1].Id, "Reversed route ends at previous origin (Sol).");
        AssertNear(route.TotalDistanceLightYears, reversed.TotalDistanceLightYears, 0.001, "Reversed route preserves total distance.");
    }

    private static void AssertTrue(bool condition, string label)
    {
        if (condition)
        {
            _passed++;
            Console.WriteLine($"  [PASS] {label}");
        }
        else
        {
            _failed++;
            Console.WriteLine($"  [FAIL] {label}");
        }
    }

    private static void AssertEqual<T>(T expected, T actual, string label)
    {
        bool equal = EqualityComparer<T>.Default.Equals(expected, actual);
        AssertTrue(equal, equal ? label : $"{label} (expected '{expected}', got '{actual}')");
    }

    private static void AssertNear(double expected, double actual, double tolerance, string label)
    {
        bool ok = Math.Abs(expected - actual) <= tolerance;
        AssertTrue(ok, ok ? label : $"{label} (expected {expected:F3} ± {tolerance}, got {actual:F3})");
    }
}
