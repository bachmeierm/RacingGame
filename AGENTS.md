# Project Guidelines: Nightshift (working title)

Arcade open world racing game in C# on Vulkan (Silk.NET). Built specifically for this game, not as a general engine.
The long term goal is a high quality game, so code and documents are written to last.

## Documents
- `GAME_DESIGN.md`: what the game is. Items marked **(Vorschlag)** are not decided; do not treat them as fixed.
- `docs/ARCHITECTURE.md`: how it is built, technical decisions and open questions.
- `docs/RHI.md`: goals, design and scope of the graphics abstraction.
- `docs/milestones/`: specification and acceptance criteria per milestone.

If code and documents disagree, point it out instead of silently picking one. Update the document in the same
change that alters a decision. Documents are short, precise and current: record decisions with their reasons and
trade-offs, not what the code already shows.

## Communication
- The owner is a software developer with more than 10 years of experience. Skip the basics, discuss trade-offs.
- Talk to the owner in German. Code, comments, commit messages and this file are in English; design and
  specification documents are in German.
- Give a clear recommendation with its reasons when asked for a decision.
- State what was verified and what was not. Driving feel can only be judged by the owner.

## Workflow
- Do not start implementing a milestone or step before the owner has approved it.
- Do not act on assumptions. If a requirement, design choice or trade-off is not settled in the documents, ask the
  owner and record the answer in the matching document. Facts that can be checked are checked, not asked.
- One branch per milestone step. The owner reviews it and merges it into `main`.
- One logical change per commit. Agents commit on their own once the change is verified; they never push, merge or
  rewrite history without being asked.
- Commit messages: imperative subject, body explaining why. Never commit a state that does not build or pass its tests.
- Before committing: build with 0 warnings, tests green, and for rendering changes a run of the Debug build with
  `--validate-shaders`.
- Stay inside the scope of the current milestone. Put ideas for later into the documents, not into the code.

## PlanetEngine
`../PlanetEngine` is the owner's other project and serves as a **reference only**.
- No project references, submodules, linked files or build dependencies on it. This repository must build alone.
- Never modify it.
- Read it for proven solutions (Vulkan setup, synchronization, render graph, bloom, tonemapping), then design for
  this game. The RHI is built new, following `docs/RHI.md`; it is not a copy.
- Do not bring over planet specifics: floating origin, quadtree terrain, atmosphere.

## Engineering Principles
- **KISS:** choose the simplest design that meets the requirement and the performance target.
- **YAGNI:** build what the current step uses. No speculative options, extension points or parameters.
- **Clean Code:** precise names, small units with one responsibility, explicit dependencies, no dead or
  commented-out code. Leave no TODO without telling the owner.
- Introduce an abstraction with its second use. The RHI is the one deliberate exception.
- When clean structure and hot path performance conflict, measure first, then keep the fast code small, isolated and
  explained.
- Fix causes, not symptoms. No workaround without naming it as one.
- Every new dependency needs the owner's approval, with its purpose and license.

## Performance (STRICT)
- Zero managed allocations per frame and per simulation step once loading is done: no LINQ, closures, boxing, string
  building, `params` arrays or `foreach` over interfaces.
- Exempt are loading, the editor and debug windows while they are open.
- Allocate up front with fixed capacities. Exceeding a capacity is an error with a clear message, not silent growth.
- Prefer `struct`, `Span<T>`, `stackalloc` for small fixed sizes and contiguous arrays over object graphs.
- Allocation tests guard the simulation step and the render loop.
- Performance claims need a Release build measurement with the numbers and the hardware.

## Code
- `unsafe` only in `RacingGame.RHI.Vulkan` and at documented native boundaries.
- SI units everywhere (m, kg, s, N, rad). Convert to km/h or degrees only for display and in data files whose
  field name carries the unit.
- World space is right-handed, Y up, vehicle forward is -Z.
- World positions are `double`, everything else is `float`. The GPU only receives camera-relative `float` positions.
- Tunable gameplay values live in data files, not in constants.
- Comment only what the code cannot say: invariants, non-obvious math, synchronization, contracts between files.
- Nullable reference types are enabled, warnings are errors.

## Simulation
- Fixed time step. Game logic and physics never read the frame time; rendering interpolates between two states.
- The simulation does not depend on graphics, windowing or input devices, so it can be tested headless.
- Vehicles are controlled through one input struct, no matter whether a player, an AI or a test drives.

## Rendering
- Frame phases: simulation, extraction of render data, rendering. Rendering never queries the simulation directly.
- All rendering goes through `RacingGame.RHI`. Vulkan types never leave `RacingGame.RHI.Vulkan`.
- Create pipelines and other long-lived GPU objects while loading, never inside the frame loop.
- Verify C# struct layouts against the shaders when they change.

## Tests
- NUnit. Test behavior and invariants (suspension settles, no NaN, same input gives same result), not trivial code.
- Check that a new test fails without the fix it covers.

## Content
- No real car brands, names or logos. Record source and license of every third-party asset when it is added.
