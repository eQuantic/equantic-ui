## MODIFIED Requirements

### Requirement: The desktop sample reaches the screen in under a second

The time from a save to the frame that draws it, measured on the Photon desktop sample under `dotnet watch`, SHALL be held to a budget of a second on its FASTEST warm save, and the measurement SHALL fail when that save is over the budget, naming the part, the value and the median beside it. The fastest is held, not the median, because a loaded machine slows some saves and never makes one faster. More saves SHALL be made before it fails, as the requirement on a machine slow for a while says.

#### Scenario: Within the bar

- **WHEN** the measuring tool times six edits of the desktop sample with the repository's budget
- **THEN** the fastest warm save's total is under 1000ms and the run passes

#### Scenario: Over a budget

- **WHEN** the same edits are held to a budget below their fastest save
- **THEN** the run fails, saying the fastest warm save, its median and the budget it is over

### Requirement: The web sample is held to a ceiling that only comes down

The time from a save to the frame that draws it, measured on the dashboard sample under `dotnet watch`, SHALL be held to a ceiling on its FASTEST warm save, set from what CI measured with room for the runner's spread. The measurement SHALL fail over the ceiling, once the saves the requirement on a machine slow for a while asks for are made. While the ceiling is more than one and a half bars, it SHALL say when the fastest save falls under half of it, so the change that made it faster lowers it in the same pull request. Within one and a half bars, where the ceiling holds the runner's spread and nothing more, it SHALL say whether the fastest save met the bar.

#### Scenario: Over the ceiling

- **WHEN** the measuring tool times the web sample with the repository's budget, and the fastest of the four edits it was asked for and of the twelve it adds is over the ceiling
- **THEN** the run fails, saying the fastest warm save, its median and the ceiling it is over

#### Scenario: A loaded runner

- **WHEN** the warm saves took 1898, 2488 and 1074ms, a median over the ceiling of 1.5s
- **THEN** the run passes on the fastest, 1074ms

#### Scenario: Far under the ceiling

- **WHEN** the fastest warm save is under half of a ceiling more than one and a half bars of a second
- **THEN** the run passes and says the ceiling can be lowered

#### Scenario: Within the runner's spread of the bar

- **WHEN** the ceiling is 1.5s and the fastest warm save is 361ms
- **THEN** the run passes and says the fastest save is under the bar of a second, inside its ceiling

## ADDED Requirements

### Requirement: A machine slow for a while is not a slow save

While no warm save has come under a time the budget names, the measurement SHALL make one more, up to twelve more than it
was asked for, with pauses that grow, so that they span minutes and not the seconds the asked ones take. It SHALL fail only
when none of them came under. It SHALL say how many more it made and what each warm save took. A run whose asked saves hold
one under the time SHALL make no more. The rule SHALL be exercised on every pull request, with no app started, against the
totals CI printed.

#### Scenario: A runner slow for as long as three saves take

- **WHEN** the three warm saves took 2472, 2004 and 1872ms against a ceiling of 1.5s, and the one after them takes 1100ms
- **THEN** the run makes no other and passes, saying one more save was made

#### Scenario: A save that became slow

- **WHEN** a change makes every warm save take longer than the ceiling
- **THEN** the run fails after twelve more saves, on a fast machine and on a slow one

#### Scenario: A fast save among slow ones

- **WHEN** one of the asked warm saves is under the ceiling and the others are over it
- **THEN** no more saves are made
