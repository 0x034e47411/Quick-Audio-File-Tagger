# Quick Audio File Tagger

An English Windows app for reviewing audio by ear, marking timestamps and tagging whole files. No game assets are included.

## Try the example project

[Download QAFT-Test.zip — usage example](https://github.com/0x034e47411/Quick-Audio-File-Tagger/releases/download/v0.1.1/QAFT-Test.zip) to practice on 12 synthetic clips (2 min 55 s). It includes the app, seven preset categories, a blank project and an answer key. No game recordings are included. The short guide inside the ZIP is in Traditional Chinese. Follow the English walkthrough below.

### Open the project

1. Extract the entire ZIP to a writable folder. Keep the subfolders together.
2. Inside **QAFT-Test**, drag **Audio** onto the included **QuickAudioFileTagger.exe**. Alternatively, run that EXE and select **Audio** in the folder picker. Select the root of the audio collection, not an individual exercise folder.
3. Look for **12 files** and **Click** as the first category. If you see **General**, reopen the exact folder containing `.quick-audio/marks.json`. Keep that file in place even though the project starts with no tags.
4. Lower the app volume before pressing **Space**. Stereo headphones help with the left and right cues.

**Use the bundled EXE for these exercises.** Its title ends in **+ local waveform fix**. It uses 64-bit arithmetic for waveform indexing so the longer examples load. The original v0.1.1 standalone EXE and Portable.zip can fail on clips longer than about 10.9 seconds at 48 kHz. They remain unchanged. WaveformFix.cs is the replacement source for QuickAudioFileTagger.cs, included for reference.

### Tag your first three clips

Select the first track under **01 Practice**. Leave **Whole file** unchecked for the first two clips.

| Track | What to do | What to check |
| --- | --- | --- |
| 01 Radio.wav | Press **Space** to play. Press **3** each time you hear a beep. | Two Beep tags near 2 s and 5 s. |
| 02 Idle.flac | Press **1** at the click and **2** when the sound cuts out. | One Click and one Dropout on the same file. |
| 03 Keys.ogg | Listen through, check **Whole file**, press **6**, then uncheck **Whole file**. | A single Clean tag with no timestamp. |

Press **Enter** to save and mark each clip **Reviewed**, then **D** to advance. **A** goes back. To correct a misplaced tag, select it with **Up/Down**, press **Delete**, replay the section and tag it again. To add a note, select the tag and type in **Selected tag note**. Click the file list to leave the text field before using shortcuts.

### Finish the listening exercise

The number keys immediately apply a category. These assignments use the original order in the example project.

| Key | Category | Listen for |
| --- | --- | --- |
| 1 | Click | A short, sharp noise |
| 2 | Dropout | A brief interruption |
| 3 | Beep | A tone in both ears |
| 4 | Left | A tone only on the left |
| 5 | Right | A tone only on the right |
| 6 | Clean | No added event. Use **Whole file**. |
| 7 | Review | Anything uncertain. Add a note for a second pass. |

- **02 Circuit** and **03 Studio** — Mark events in engine sounds, music and ambience. Keep Answers.csv closed until you finish.
- **04 同名測試** — Search for **take.wav**. Give the two files different notes on their tags, save and reopen Audio to verify that the notes stay with the correct relative paths. Clear the search before continuing.
- **05 Endurance** — Try **Loop** on the 60-second clip. Click the waveform to replay a section. Use **Ctrl+Left/Right** for one-second jumps or hold **Shift** as well for 0.1-second steps.

### Check your work or start over

Clear the search, select **All categories** and filter by **Reviewed**. You should see 12 files after confirming each one. Choose **Export CSV** and save as **MyTags.csv** outside Audio. Keep **Answers.csv** intact.

Compare the relative file paths, categories and times against **Answers.csv**. The key has 21 timestamped events and 3 whole-file Clean tags. Ignore your optional Review tags. A half-second margin is a useful starting point for manual reactions. MP3 playback may also include decoder padding. The answer key uses **Whole file** where the export leaves the seconds field blank.

To repeat the exercise without losing your work, close the app and extract the original ZIP to a new folder.


## Download and upgrade

Download [Portable.zip](https://github.com/0x034e47411/Quick-Audio-File-Tagger/releases/download/v0.1.1/Portable.zip) and extract it to a writable directory. Close the previous version before replacing the executable. Open the same audio folder to reuse your project. Version 0.1.1 uses English for app controls, messages and new default categories. Existing category names and notes keep their original text. Windows dialogs and system errors may use the operating system language.

## Use

Run QuickAudioFileTagger.exe on Windows with .NET Framework 4.8 and Media Foundation. Select a writable folder or drag a folder onto the executable. The app recursively scans WAV, MP3, FLAC and OGG Vorbis. It skips linked directories. The **Open folder** button starts another window. Avoid editing one directory in two windows.

1. Search by relative path and filter by status or category. Choose a file and click the waveform or use the seek slider. Space toggles playback and Esc stops it. The loop checkbox enables repeat playback.
2. Choose or create a category. Press S for a point tag, or enable **Whole file** first for a whole-file tag. Add more tags as needed. The note box edits the selected assignment. Category creation, renaming, confirmed deletion and imported changes save the entire project immediately. Deleting a category also deletes its assignments.
3. Press Ctrl+S to save, or Enter to mark the file reviewed and save. The project is stored in .quick-audio/marks.json under the chosen folder. The previous save becomes marks.json.bak. To restore it, close the app and keep a separate copy of the current file before restoring the backup. Moving or renaming an audio file changes its identity.
4. Export JSON for the saved project or CSV for one row per tag, including a blank row for untagged files. Whole-file tags have an empty seconds cell. CSV prefixes formula-like text with an apostrophe. JSON retains the original text.
5. Import legacy SF25 marks.json with **Import legacy tags**. Relative paths take priority, followed by a unique filename. Missing or ambiguous matches are skipped. Points use SF25 Breakup and noBreakup becomes SF25 No Breakup. Do not use this command to open a project from a different general-purpose tagger.

## Shortcuts

A/D moves between files. Ctrl+Home/End jumps to the first/last file. Ctrl+Left/Right seeks one second, with Shift for 0.1 seconds. Up/Down selects assignments. Delete removes the selected assignment. Number keys 1–9 including the numeric keypad apply categories in list order. Leave search and note fields before using letter shortcuts.

## Limits

NAudio uses Windows Media Foundation for WAV, MP3 and FLAC. NVorbis handles OGG Vorbis. Codec support varies by machine. Mono and stereo are rendered to 48 kHz stereo PCM16 for preview, limited to 256 MiB of decoded audio (about 23 minutes). Preview uses memory and a temporary WAV. Times follow decoded playback, which may include encoder delay or padding. Audio sources are not edited.

## Build and test

In the extracted source directory run ./build.ps1 from PowerShell as a regular user. This uses the 64-bit .NET Framework compiler and replaces the local executable. Both managed dependencies and their licenses are embedded. FFmpeg is only used to generate synthetic fixtures by the test runner.

Run ./tests/run.ps1 from that directory with FFmpeg on PATH. The test creates a unique AudioTaggerTest-* directory with generated audio, logs, exports and a screenshot. It uses a Windows audio output device at zero application gain, opens confirmation dialogs briefly, and leaves the directory for inspection. No administrator rights are needed. See TEST-REPORT.md and tests/results.txt.
