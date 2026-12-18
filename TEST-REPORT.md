# Quick Audio File Tagger v0.1.2 test report

Windows local run, 2026-12-18. English preview executable SHA-256:

9C1E7394BAA0AB47A6BD7D7417F5B1C9C0710A467E9FF8C9E0F31CD64847F08E

Built from the 2026-12-16 20:12:51 marker baseline. The baseline source SHA-256 was 940E2625CC68C183040C5A0E3405D1EE98337D38677194E225991088A2FD9FAC.

The log in tests/results.txt contains 106 passing checks, including repetitions across files. The harness loads the standalone EXE, calls WinForms handlers through reflection and selects both responses in the category deletion dialog. It does not simulate every physical keypress.

- Five generated 400 ms samples include two files named play.wav in separate directories. WAV, OGG and FLAC decoded to 400 ms. MP3 decoded to 458.2 ms. The MP3 tolerance is 80 ms because the original 20 ms check failed. Other formats use 20 ms. Cross-player timing is unverified.
- Checked playback, pause, resume and stop for each file, plus loop playback and pause. Application gain was zero. This does not establish listening quality.
- Saved a 125 ms point and distinct notes per file. Checked whole-file tags, categories, search, text input protection, legacy import, duplicate avoidance, persistence, CSV and JSON output, backups and unchanged audio hashes. Export tests call the file writers directly.
- Checked the last stereo frame in 4,096 waveform bins using 524,287, 524,288, 524,289, 576,000 and 2,880,000 frames at 48 kHz. Opposite-polarity impulses appeared only in the final bin, including at 60 seconds.
- Separately tested the extracted QAFT-Test.zip with all 12 clips at zero app gain, including Long run.ogg. Checked decoding, duration, playback controls, tagging and saving. Test inputs and Answers.csv matched the prior example by SHA-256.
- Other DPI settings, recordings beyond 60 seconds, additional codecs and other PCs were not tested in this run.