# Advanced Software Engineering Portfolio

Documentation hub for Component 1 (**3D Star Chart & Space Simulation — `StarChart3D`**) and upcoming portfolio components.

## Assignment 1 — `StarChart3D` Highlights
- **Real Astronomical Catalogue (`StarCollection`, `CatalogueNameGenerator`):** Quote-aware RFC-4180 CSV parser supporting `hyg_stars.csv` (10,306 stars), `bigstarchart.csv` (2,000 stars), and `starchart.csv` (493 valid stars after filtering `100000` pc unknown-parallax sentinels), with Bayer/Flamsteed, Gliese, HIP, HD, HR, and HYG fallback naming.
- **High-FPS 3D Visualization (`Camera3D`, `StarRenderCache`, `StarViewportPanel`, `SpectralColorMapper`):** Precomputed light-year cache, two-tier GDI+ star rasterization, cached `MeasureString` sizes, MK + B-V spectral colour mapping, equatorial sector grid (`SectorGridRenderer`), and Elite-style 3D scanner dish (`ScannerRadarRenderer`).
- **3D Movement & Astrogation (`StarFlightAnimator`, `SpaceDustField`, `NavigationMath`, `RoutePlanner`):** Smooth cubic-eased star-to-star flight with corridor-aligned True Auto-Pilot, $O(1)$ wrapping 3D space dust streaks, `double`-precision distance/bearing/path calculations, spatial-hash A* multi-hop jump planning, and reversible routes.
- **6-DOF Spaceflight (`SpaceshipFlightController`, `SpaceshipModel3D`, `StarTelemetry`):** Quaternion free-flight mode (`F`), 19-vertex / 34-face starfighter mesh with wingtip strobes and 3D exhaust trail particles, autonomous route-corridor capture, free-flight proximity scanning, and stellar astrophysics telemetry.

Use the navigation bar above to browse the generated XML **API** reference (`api/`), or see [README.md](README.md), [AI_programming_log.md](AI_programming_log.md), and [AI_domainExpert_log.md](AI_domainExpert_log.md) in the repository root.
