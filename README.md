# Advanced Software Engineering
## Semester 1 2026

Fill in your details and get them correct, delete this line when done. Correctly filling in ReadMe.md is generously part of the marking scheme!
# Name: [Your Name]
# Group: [Your Group (look on your timetable)]
# Course: [Your Course]
# Tutor: [Your Tutor]

### [YouTube Demo Link for Assignment1](https://insertYourLinkHere)

### [YouTube Demo Link for Assignment2](https://insertYourLinkHere)

Feel free to delete any of the information below to tidy up your readme, but do not delete the above information as it is used for marking and do not delete any files in the repo as some are used for building documentation for your assignments.

---

## Assignment 1: AI Programming — 3D Star Chart & Space Simulation

### Choice of AI System and Rationale
For Component 1, I used an AI coding assistant (**Gemini** via the Antigravity IDE agentic workflow) acting as a junior developer under my direction, while maintaining separate logs for domain knowledge ([AI_domainExpert_log.md](AI_domainExpert_log.md)) and programming prompts, generated code, and critical reviews ([AI_programming_log.md](AI_programming_log.md)).

I chose this setup over unguided "vibe programming" or inline-only autocomplete because:
- Generating 3D perspective math, HYG astronomical CSV parsing, and interactive simulation code benefits from strong reasoning and multi-file consistency, while still allowing me to inspect, compile, test, and critique every class before committing.
- Separating domain queries (astronomy coordinate systems, parsecs to light-years, HYG sentinel values, spectral colour mapping, bearing/path angles) from code generation prevents domain misconceptions from leaking silently into C# logic.
- Every sub-feature is developed on feature branches and verified locally with `.NET 10` builds and tests rather than blindly accepted.

### Environment Setup Instructions
1. **IDE / Tooling:** Visual Studio 2022/2026 (with the *.NET Desktop Development* workload) or the .NET 10 SDK CLI (`dotnet`).
2. **Target Framework:** `.NET 10` (`net10.0-windows`, Windows Forms + `System.Numerics` 3D projection engine, zero external NuGet dependencies required).
3. **Opening & Running the Project:**
   - Open `01Assignment1_AIprogramming_3DstarChart/StarChart3D.sln` in Visual Studio and press `F5`, **or**
   - From a terminal in `01Assignment1_AIprogramming_3DstarChart`:
     ```powershell
     dotnet restore StarChart3D.sln
     dotnet build StarChart3D.sln
     dotnet run --project StarChart3D/StarChart3D.csproj
     ```
4. **Running the Automated Verification Suite (32 checks across Features 1–4):**
   ```powershell
   dotnet run --project StarChart3D.Tests/StarChart3D.Tests.csproj
   ```

### Project Overview & Class Structure
An interactive `.NET 10` 3D Star Chart & Elite-inspired Spaceflight Simulation built on the Astronexus HYG v4.1 stellar catalogue:
- `01Assignment1_AIprogramming_3DstarChart/StarChart3D/`
  - `Program.cs` — Application entry point (`STAThread`, WinForms initialization, and `--verify-data` CLI check).
  - `MainForm.cs` — Main window hosting the toolbar (dataset switcher, proper-name filter, labels, dust, sector grid, 6-DOF flight toggle, intro replay, camera reset), docked Local Stars & A* Route Planner side panel, and 3D viewport.
  - `Star.cs` — Domain model for a star (`Id`, catalogue IDs, `ProperName`, `CatalogueName`, `DisplayName`, `HasProperName`, RA/Dec, parsecs & light-years `PositionLightYears`, magnitudes, spectral class).
  - `CatalogueNameGenerator.cs` — Generates deterministic astronomical catalogue designations (Bayer/Flamsteed, Gliese, HIP, HD, HR, HYG) with binary-component disambiguation.
  - `StarCollection.cs` — Header-mapped, quote-aware HYG CSV loader, sentinel filter, dataset discovery, and spatial/name query repository.
  - `Camera3D.cs` — 3D perspective camera supporting both orbit/pan navigation and custom 6-DOF chase-camera poses.
  - `SpectralColorMapper.cs` — Maps MK spectral classes (`O..M`, `D`, `W`, `C/R/N/S`, `sd`/`d` prefixes) and B-V colour indices to display colours.
  - `StarFlightAnimator.cs` — Cubic ease-in-out 3D trajectory animator for initial approach and star-to-star jumps.
  - `SpaceDustField.cs` — $O(1)$ wrapping camera-relative 3D cosmic dust simulation with velocity-scaled flight streaks.
  - `NavigationMath.cs` — Computes `double`-precision interstellar distance (ly), equatorial bearing (`0°–360°`), and vertical path inclination (`-90°–+90°`) for nearest local stars.
  - `SpaceshipFlightController.cs` — Quaternion-based 6-DOF spaceship attitude physics (pitch, yaw, roll, throttle, afterburner boost) and chase-cam controller.
  - `SpaceshipModel3D.cs` — Low-poly Elite-style 3D starfighter mesh renderer with back-face culling, painter's sorting, directional shading, and thruster plumes.
  - `RoutePlanner.cs` — 3D spatial-hash-accelerated A* pathfinder computing optimal multi-hop routes within a configurable max jump range.
  - `SectorGridRenderer.cs` — 3D heliocentric equatorial sector grid (`10 / 25 / 50 / 100 ly` rings and cardinal RA axes).
  - `ScannerRadarRenderer.cs` — Classic Elite-style 3D elliptical scanner radar with vertical star elevation stalks.
  - `StarTelemetry.cs` — Computes derived solar luminosity ratio ($L/L_\odot$), Ballesteros effective surface temperature (K), and catalogue cross-references.
  - `StarRenderCache.cs` — Precomputes light-year positions, resolved spectral colours, and label priority weights once per dataset load for high-FPS rendering.
  - `StarViewportPanel.cs` — Double-buffered 3D viewport with two-tier GDI+ star rasterization, cached label sizes, live FPS HUD, star click-picking, dust, sector grid, 3D spaceship rendering, and route-contact auto-guidance.
  - `Data/*.csv` — Bundled HYG star datasets (`hyg_stars.csv` with 10,306 stars, `bigstarchart.csv` with 2,000 stars, and `starchart.csv` with 499 rows / 493 valid after filtering unknown-parallax sentinels), switchable at runtime via the toolbar selector.
- `01Assignment1_AIprogramming_3DstarChart/StarChart3D.Tests/`
  - `Program.cs` — Self-contained 32-assertion verification suite covering CSV loading, catalogue naming, spectral colours, 3D camera clamping, navigation math, A* route planning, 6-DOF flight, and telemetry.

---


[Details on how to create a project in these repo directories.](https://github.com/LeedsBeckettUniversityASE/ASEresources/blob/main/VisualStudioProjects.md)

## Assignments

You must be logged into myBeckett to view the assignment spec. Sync your browswer with your LBU account.

[Assignment Specification](https://leedsbeckett-my.sharepoint.com/:b:/g/personal/d_mullier_leedsbeckett_ac_uk/IQAfMN9DgVEdQJIvbNKtkIhCAe4herw6o4nj_Iun4tXZeNU?e=JiytOR)

**See The Assignment Specification for assignment dates**. They are not repeated here becuase software engineers do not repeat things as this leads to bugs.
### [Useful Links for the Assignments](https://github.com/LeedsBeckettUniversityASE/ASEresources/blob/main/UsefulLinks.md).
These links are likely to be updated as more information is added, so check reqularly.
## Assignment 1: AI Programming 3D Star Chart
See the assignment spec for details. You are expected to implement a 3D star chart using AI programming techniques. The star chart should allow users to visualise stars in a three-dimensional space, with features such as zooming, rotating and filtering based on star properties.

You must explain your code in your demo or you will be asked to do it again/a live demo.

Edit the YouTube Link above, the part in the square brackets is the text you see and doesn't need to change. Put the url of your demo inside the round brackets and check it clicks through to your demo.

## Assignment 2: BOOSE Programming Language interpreter
See the assignment spec for details. You are expected to implement an interpreter for the BOOSE programming language. The interpreter should be able to parse and execute BOOSE code, handling various constructs such as variables, loops, conditionals, and functions.

You must explain your code in your demo or you will be asked to do it again/a live demo.

Edit the YouTube Links above, the part in the square brackets is the text you see and doesn't need to change. Put the url of your demo inside the round brackets and check it clicks through to your demo.

# Submitting Assignments
This applies to **both** assignments.

**You MUST do all of these steps or you will lose marks**. All details are in the **Assignment Specification**.

Apologies if this all seems a bit patronising but every year I get a handful who take longer to process than everyone else combined because they don't read instructions.
### All code must be part of the Classroom50 Classroom, using the this template repo. You should not commit after the deadline.
### You must provide a YouTube Demo that is uploaded as public but unlistable and the link must be provided in this README.md file above (edit the link). 
The demo should showcase the functionality of your assignments and demonstrate your understanding of the code. You must use a microphone and explain your code. 
See Assignment Specification and [YouTube demo software document](https://github.com/LeedsBeckettUniversityASE/ASEresources/blob/main/Recording_A_YouTube_Demo.md)
### You MUST submit links to your video, repo and upload your source code directory to **myBeckett**, this is the official submission that records your hand in time, 
If you do not do this on time it is officially not handed in/late.

[University's Flexible Submission Policy](https://drive.google.com/file/d/108-9vWaaakjDZKFBI6SffSGaSzmYbNJk/view?usp=sharing)

[University's Extenuating Circumstance Policy](https://www.leedsbeckett.ac.uk/student-information/exams-assessments-and-awards/mitigation-and-extenuating-circumstances/)

**Module Leaders cannot give out extensions, so don't ask, instead click the above link**

