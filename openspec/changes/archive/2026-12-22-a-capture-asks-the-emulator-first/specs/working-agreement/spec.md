## MODIFIED Requirements

### Requirement: A picture in the README is a capture, taken again when its screen changes

Every picture the root `README.md` shows of a sample SHALL be a capture on record in
`assets/readme/captures.json`, which names the files the pictured screen is written in and the digest
each had when the picture was taken. The test suite SHALL fail when one of those files changes,
naming the picture and the target of `scripts/capture-readme.sh` that takes it again, and SHALL pass
again only when the record holds the files as they are. A picture SHALL be still, or a GIF whose record names its still, the
PNG of the same name, which every package's readme SHALL show in its place, since nuget.org gives an
animated image no control to stop it and GitHub gives one. A picture SHALL be written in the README as a Markdown
image named by its path in the repository, which GitHub draws on every branch and in a fork. A package's readme SHALL be that README with each picture at its full address under the tag of
the package's own release, written when the package packs, since nuget.org shows a readme's HTML as
text and draws nothing from a path.

A capture taken on an Android emulator SHALL be taken only once the emulator's status bar has said it allows its demo
mode, has then been commanded, and says it is in it, and only while the app's own window is up and the system's splash
screen is not. What never comes SHALL fail the target by name, with what the script changed on the emulator put back.

#### Scenario: A pictured screen changes

- **WHEN** a file a picture's screen is written in changes
- **THEN** `ReadmeCapturesTests` fails, naming the picture, its target and the file

#### Scenario: The picture was taken again

- **WHEN** the picture is taken again and the files are recorded with `EQ_UPDATE_README_CAPTURES=1`
- **THEN** the test passes

#### Scenario: A picture nobody recorded

- **WHEN** `README.md` shows a picture that has no entry in the record, or the folder holds a file
  the README does not show
- **THEN** the test fails, naming it

#### Scenario: A picture named another way

- **WHEN** `README.md` names a file of `assets/readme` through an `<img>` tag, a link, a full address
  or a path written another way
- **THEN** the test fails, naming it, since GitHub or nuget.org would not draw it

#### Scenario: A picture that moves

- **WHEN** the folder holds a picture that moves, an animated GIF or a PNG with an animation chunk, and its
  record names no still, or a still that is not the PNG of the same name, or a still that moves
- **THEN** the test fails, naming it

#### Scenario: A GIF with its still

- **WHEN** `README.md` shows `hero.gif`, and its record names `hero.png`, a PNG that does not move
- **THEN** the test passes, GitHub draws the GIF, and every package's readme shows `hero.png` at its
  release's address where the README shows the GIF

#### Scenario: A package packs

- **WHEN** a package packs
- **THEN** the readme inside it is `README.md` byte for byte, but for each picture's path, which is
  the picture's address under `v<the package's version>`, and each GIF, which is its still

#### Scenario: A capture of nothing

- **WHEN** a capture holds almost no colour under its status bar
- **THEN** `scripts/capture-readme.sh` refuses it where it is taken, and a phone target takes it again
  for up to a minute, since that is an app that has not drawn yet

#### Scenario: A python3 with no Pillow

- **WHEN** a target of `scripts/capture-readme.sh` runs with a `python3` that has no Pillow
- **THEN** it fails before it builds anything, saying Pillow is missing

#### Scenario: A screenshot that cannot be taken

- **WHEN** the simulator or the emulator refuses a screenshot
- **THEN** the target fails after that one try, with the refusal's own words

#### Scenario: A check that refuses for another reason

- **WHEN** the check refuses a capture for a reason other than a picture of nothing
- **THEN** the target fails after that one try, with the check's own reason

#### Scenario: A repository on an external volume

- **WHEN** the repository lives where the simulator may not write, as an external volume under `/Volumes`
- **THEN** the simulator's screenshot is written into the user's temporary directory and moved into the
  raw captures, and the target takes its pictures

#### Scenario: A status bar that notices late

- **WHEN** the emulator's status bar notices the setting that allows its demo mode only some time after it is written
- **THEN** no command is sent before it does, and every picture shows 9:41

#### Scenario: A status bar that never allows its demo mode

- **WHEN** a minute passes and the status bar has not said it allows its demo mode
- **THEN** the target fails naming the demo mode, takes no picture, and puts the emulator's settings back

#### Scenario: A splash screen

- **WHEN** the system still shows the app's splash screen
- **THEN** no picture is taken, and after a minute of it the target fails naming the splash screen

#### Scenario: An Android that cannot say

- **WHEN** the emulator runs an Android older than 12, whose status bar does not say whether it is in its demo mode
- **THEN** the target fails before it builds anything, naming the emulator's Android and the one it needs
