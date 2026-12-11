# AI Domain Expert Log — Astronomy & 3D Star Chart

This log records domain-specific queries and verified astronomical facts used to design Component 1 (3D Star Chart & Space Simulation), kept separate from programming implementation prompts.

---

## Entry 1 — Phase 0: Sourcing and Verifying Real Star Catalogue Data (HYG v4.1)

**Timestamp:** 2026-12-04

### Domain Query
> What real, open star catalogue provides 3D coordinates, distances, magnitudes, spectral classes, and star designations suitable for rendering at least 2,000 stars around Sol, and what data quirks or units does it use?

### Domain Findings & Verification
- **Dataset:** Astronexus **HYG Stellar Database v4.1** (`hygdata_v41.csv`, 119,626 rows, 37 columns), combining Hipparcos, Yale Bright Star, and Gliese catalogues.
- **Key Columns Used:**
  - `id`: Unique HYG integer ID (`0` = Sol).
  - `proper`: Common proper name when one exists (e.g., `Sol`, `Sirius`, `Proxima Centauri`, `Vega`, `Tau Ceti`). Only 465 rows out of 119,626 have a `proper` name.
  - `hip`, `hd`, `hr`, `gl`, `bf`: Standard astronomical catalogue identifiers (Hipparcos, Henry Draper, Harvard Revised / Bright Star, Gliese, Bayer-Flamsteed).
  - `bayer`, `flam`, `con`: Bayer Greek-letter abbreviation, Flamsteed number, and 3-letter IAU constellation code (e.g., `Cet`, `Ori`, `Cen`).
  - `ra`, `dec`: Right Ascension (in decimal hours, 0–24) and Declination (in decimal degrees, -90 to +90).
  - `dist`: Distance from Sol in **parsecs** (`1 parsec ≈ 3.26156 light-years`).
  - `x`, `y`, `z`: Heliocentric Cartesian coordinates in **parsecs**, aligned to the equatorial coordinate system (`+X` towards RA = 0h, Dec = 0°; `+Y` towards RA = 6h, Dec = 0°; `+Z` towards Dec = +90° / North Celestial Pole).
  - `mag`: Apparent visual magnitude (lower/negative = brighter, e.g., Sol = `-26.7`, Sirius = `-1.44`).
  - `spect`: Morgan–Keenan (MK) spectral classification string (e.g., `G2V`, `K3V`, `B9`, `M5.5Ve`), indicating surface temperature/colour class (`O, B, A, F, G, K, M`, plus white dwarfs `D`, carbon stars `C`/`R`/`N`, Wolf-Rayet `W`, etc.).

### Critical Domain Edge Cases Identified
1. **Sentinel Unknown-Distance Value (`100000.0` parsecs):**
   - 10,225 stars in `hygdata_v41.csv` lack a reliable parallax measurement and are assigned `dist = 100000.0` pc. Including them unaltered creates an artificial spherical shell at 326,156 light-years in 3D space. These should be filtered out (or handled explicitly) when building the local 3D star chart.
2. **Parsecs vs. Light-Years:**
   - HYG `dist`, `x`, `y`, and `z` are stored in **parsecs**, whereas the assignment specification (Feature 3) asks for distances in **light-years**. Conversion factor: `1 pc = 3.26156 ly`.
3. **Missing Spectral Classes & Unnamed Stars:**
   - 3,048 stars in the full catalogue have an empty `spect` field, so the colour mapper must have a safe default/unknown colour.
   - Most stars (~99.6% of HYG) have an empty `proper` field, so a deterministic astronomical catalogue naming strategy (preferring Bayer/Flamsteed + constellation `bf`, Gliese `gl`, Hipparcos `HIP <id>`, Henry Draper `HD <id>`, or `HYG <id>`) is needed.

---

## Entry 2 — Feature 1: Curating Local Star Data & Spectral Prefix Observations

**Timestamp:** 2026-12-07

### Domain Query
> How should we curate a local subset of `hygdata_v41.csv` with at least 2,000 real stars for responsive 3D rendering, and what real-world formatting anomalies appear in `bf` and `spect` columns?

### Domain Findings & Verification
- **Curated Dataset (`Data/hyg_stars.csv`):**
  - Filtered `hygdata_v41.csv` to exclude sentinel `dist >= 99999` (unknown parallax) and selected the union of:
    1. All stars with a `proper` name (`461` stars with valid distances),
    2. All stars within `40` parsecs / ~130.5 light-years of Sol (`5,984` stars),
    3. All naked-eye bright stars with `mag <= 6.0` (`4,966` stars).
  - Sorted ascending by distance from Sol (`id = 0` first). Total: **10,306 real stars** (461 proper-named, 9,845 unnamed), ~2.86 MB on disk.
- **Observed Data Quirks in `hyg_stars.csv`:**
  - `bf` strings contain irregular padding and concatenated Flamsteed+Bayer tokens, e.g., `"61    Cyg"` and `"52Tau Cet"`.
  - Multiple components in a binary system share the same `bf` value (e.g., `61 Cyg A` (`id=103879`) and `61 Cyg B` (`id=103883`) both have `bf = "61    Cyg"` and `flam = "61"`, `con = "Cyg"`, while `gl` differentiates them as `"Gl 820A"` and `"Gl 820B"`).
  - Famous stars such as Tau Ceti (`id=8087`) have an empty `proper` field in HYG v4.1 because "Tau Ceti" is a Bayer designation rather than an IAU proper name.
  - `spect` first characters include lowercase dwarf/subdwarf/peculiar prefixes (`a`, `d`, `f`, `g`, `k`, `m`, `p`, `s`) such as `dM5.5e` (Gl 65A/B) and white dwarf `DA2` (Sirius B / Gl 244B), which must be accounted for when mapping spectral class colours in Feature 2.

---

## Entry 3 — Feature 1: Astronomical Catalogue Naming Hierarchy

**Timestamp:** 2026-12-07

### Domain Query
> What is the standard astronomical precedence for naming stars that lack a traditional IAU proper name?

### Domain Findings & Verification
1. **Bayer Designation** (`Bayer` + `Constellation`, e.g., `Tau Cet`, `Eps Ind`) — Greek letter abbreviation plus 3-letter IAU constellation code.
2. **Flamsteed Designation** (`Flamsteed` + `Constellation`, e.g., `61 Cyg`) — Numerical star position within the constellation.
3. **Gliese Catalogue of Nearby Stars** (`Gl`, e.g., `Gl 65A`, `Gl 244B`, `GJ 1111`) — Standard designation for nearby red/white dwarfs lacking Bayer/Flamsteed labels.
4. **Hipparcos (`HIP`), Henry Draper (`HD`), Harvard Revised (`HR`)** — Large astrometric/spectroscopic survey numbers when brighter/nearby designations are absent.
5. **HYG Database ID (`HYG <id>`)** — Guaranteed unique fallback.
- **Multi-star systems:** Companion stars (`Component >= 2`) must receive a component suffix (`B`, `C`, etc.) or unique disambiguator so binary pairs like `61 Cyg` (`id=103879`) and `61 Cyg B` (`id=103883`) do not collide.

---

## Entry 4 — Feature 2: Morgan–Keenan Spectral Class Colours & B-V Color Index

**Timestamp:** 2026-12-11

### Domain Query
> How do Morgan–Keenan spectral classifications (`O, B, A, F, G, K, M`, plus `D`, `W`, `C/R/N/S`) map to visual star colours, and how should missing or prefixed HYG spectral strings (such as `sdM4` or `dM5.5e`) be interpreted?

### Domain Findings & Verification
- **Main Sequence Temperature Sequence (Oh Be A Fine Girl/Guy, Kiss Me):**
  - **O / B:** Hot blue to blue-white (>10,000 K)
  - **A / F:** White to yellow-white (~6,000–10,000 K)
  - **G:** Solar yellow (~5,200–6,000 K, e.g. Sol = `G2V`)
  - **K:** Orange (~3,700–5,200 K, e.g. Toliman = `K1V`)
  - **M:** Cool red-orange dwarfs and giants (<3,700 K, e.g. Proxima Centauri = `M5Ve`)
- **Non-Standard Prefixes in HYG v4.1:**
  - `dM5.5e` uses a lowercase `d` (dwarf) prefix before `M`.
  - `sdM4` (Barnard's Star) uses a `sd` (subdwarf) prefix before `M`. Taking `spect[0]` directly would misclassify Barnard's Star as `S`-type or unknown instead of red dwarf `M`.
  - `DA2` / `DZ` denote white dwarfs (`D` class, hot blue-white degenerate stars), distinct from lowercase `d` dwarf prefixes.
- **B-V Color Index (`ci`) Fallback:**
  - When `spect` is blank (3,048 stars in full HYG), the photometric B-V index (`ci`, negative = hot blue, ~0.65 = yellow like Sol, >1.4 = cool red) provides a reliable fallback colour estimate.

---

## Entry 5 — Feature 3: 3D Interstellar Distance, Bearing, and Path Angle Calculations

**Timestamp:** 2026-12-11

### Domain Query
> Given two stars at heliocentric equatorial Cartesian coordinates $(x_1, y_1, z_1)$ and $(x_2, y_2, z_2)$ in parsecs, how do we calculate interstellar distance in light-years, equatorial bearing in degrees ($0^\circ\text{--}360^\circ$), and vertical path inclination in degrees ($-90^\circ\text{--}+90^\circ$)?

### Domain Findings & Verification
- **Displacement Vector in Light-Years:**
  $$\Delta x = (x_2 - x_1)\cdot 3.26156, \quad \Delta y = (y_2 - y_1)\cdot 3.26156, \quad \Delta z = (z_2 - z_1)\cdot 3.26156$$
- **Euclidean 3D Distance (Light-Years):**
  $$d = \sqrt{\Delta x^2 + \Delta y^2 + \Delta z^2}$$
- **Bearing (Equatorial Azimuth, $0^\circ\text{--}360^\circ$):**
  - $\text{bearing} = \operatorname{atan2}(\Delta y, \Delta x) \cdot \frac{180}{\pi}$, wrapped to $[0^\circ, 360^\circ)$ by adding $360^\circ$ when negative. Notice that from Sol $(0, 0, 0)$, this matches the star's Right Ascension angle ($\text{RA}_h \times 15^\circ$).
- **Path (Vertical Inclination / Declination-equivalent, $-90^\circ\text{--}+90^\circ$):**
  - $\text{planar} = \sqrt{\Delta x^2 + \Delta y^2}$, $\text{path} = \operatorname{atan2}(\Delta z, \text{planar}) \cdot \frac{180}{\pi}$. From Sol, this corresponds directly to the star's Declination (e.g., Proxima Centauri at $\text{Dec} \approx -62.7^\circ$ gives Path $\approx -62.7^\circ$).

---

## Entry 6 — Feature 4: Stellar Luminosity & Effective Surface Temperature Estimates

**Timestamp:** 2026-12-12

### Domain Query
> How can we estimate a star's visual luminosity relative to the Sun ($L/L_\odot$) and its approximate surface temperature (Kelvin) from HYG's `absmag` and `ci` (B-V colour index) fields?

### Domain Findings & Verification
- **Visual Luminosity Relative to Sol ($L / L_\odot$):**
  - Each step of 5 magnitudes corresponds to a $100\times$ brightness ratio ($10^{0.4} \approx 2.51189$ per magnitude). Using Solar visual absolute magnitude $M_{V,\odot} \approx 4.83$:
    $$L / L_\odot = 10^{0.4 \cdot (4.83 - M_V)}$$
  - Example: Sirius ($M_V = 1.45$) yields $\approx 22.5\,L_\odot$; Proxima Centauri ($M_V = 15.45$) yields $\approx 5.7\times 10^{-5}\,L_\odot$.
- **Effective Surface Temperature from B-V Colour Index (Ballesteros' Formula):**
  - Approximates photospheric blackbody temperature from photometric `ci` ($B - V$):
    $$T \approx 4600 \left(\frac{1}{0.92(B - V) + 1.7} + \frac{1}{0.92(B - V) + 0.62}\right)$$
  - Example: Sol ($B - V = 0.656$) yields $\approx 5720\,\text{K}$ (close to actual $5778\,\text{K}$). Clamping $B-V$ to $[-0.4, 2.5]$ prevents denominator division near zero on extreme outliers.
