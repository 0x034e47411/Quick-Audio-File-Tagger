# Quick Audio File Tagger

An English Windows app for reviewing audio by ear, marking timestamps and tagging whole files. No game assets are included.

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
