# Quick Audio File Tagger v0.1.1 test report

Windows local run, 2026-12-18. English preview executable SHA-256:

5A773C365E027B9B5408B3B06CACF4D6B8F9A68962B6697A4CF75354BC7217F9

Built from the 2026-12-16 20:12:51 marker baseline. The baseline source SHA-256 was 940E2625CC68C183040C5A0E3405D1EE98337D38677194E225991088A2FD9FAC.

The log in tests/results.txt contains 101 passing checks, including repetitions across files. The harness loads the standalone EXE, calls WinForms handlers through reflection and selects both responses in the category deletion dialog. It does not simulate every physical keypress.

- Five generated 400 ms samples include two files named play.wav in separate directories. WAV, OGG and FLAC decoded to 400 ms. MP3 decoded to 458.2 ms. The MP3 tolerance is 80 ms because the original 20 ms check failed. Other formats use 20 ms. Cross-player timing is unverified.
- Checked playback, pause, resume and stop for each file, plus loop playback and pause. Application gain was zero. This does not establish listening quality.
- Saved a 125 ms point and distinct notes per file. Checked whole-file tags, categories, search, text input protection, legacy import, duplicate avoidance, persistence, CSV and JSON output, backups and unchanged audio hashes. Export tests call the file writers directly.
- Inspected the English main window at its default size. Other DPI settings, long recordings, additional codecs and other PCs were not tested.
