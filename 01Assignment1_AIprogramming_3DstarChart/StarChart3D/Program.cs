namespace StarChart3D;

/// <summary>
/// Application entry point for the 3D Star Chart application.
/// </summary>
internal static class Program
{
    /// <summary>
    /// The main entry point for the application.
    /// Passing <c>--verify-data</c> runs a headless data-loading verification check and exits.
    /// </summary>
    [STAThread]
    static int Main(string[] args)
    {
        if (args.Contains("--verify-data", StringComparer.OrdinalIgnoreCase))
        {
            return VerifyStarData();
        }

        ApplicationConfiguration.Initialize();
        Application.Run(new MainForm());
        return 0;
    }

    private static int VerifyStarData()
    {
        IReadOnlyList<string> datasets = StarCollection.GetAvailableDatasetPaths();
        foreach (string path in datasets)
        {
            var ds = new StarCollection(path);
            Console.WriteLine($"Dataset {Path.GetFileName(path)}: {ds.Count} stars (Proper: {ds.ProperNamedCount}, Skipped: {ds.SkippedRowCount})");
        }

        StarCollection collection = StarCollection.LoadDefault();
        Star? sol = collection.FindById(0);
        Star? tauCeti = collection.FindById(8087);
        Star? cyg61A = collection.FindById(103879);
        Star? cyg61B = collection.FindById(103883);
        IReadOnlyList<Star> nearest = sol is not null
            ? collection.GetNearestStars(sol.PositionLightYears, 5, sol)
            : Array.Empty<Star>();

        Console.WriteLine($"Default loaded stars: {collection.Count} (Proper-named: {collection.ProperNamedCount}, Skipped: {collection.SkippedRowCount})");
        Console.WriteLine($"Sol: {sol}");
        Console.WriteLine($"Tau Ceti (unnamed in HYG proper): {tauCeti}");
        Console.WriteLine($"61 Cyg A: {cyg61A}");
        Console.WriteLine($"61 Cyg B: {cyg61B}");
        Console.WriteLine("Nearest 5 stars to Sol:");
        foreach (Star star in nearest)
        {
            Console.WriteLine($"  - {star}");
        }

        return collection.Count >= 2000 && sol is not null && datasets.Count >= 3 ? 0 : 1;
    }
}
