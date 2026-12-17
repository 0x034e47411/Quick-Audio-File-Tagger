# Quick Audio File Tagger

A Windows desktop tool for quickly auditioning large sets of audio files and tagging time points by ear, with keyboard-first operation.

> Status: early development, private repository. Not publishable yet. The generic version is in progress and currently needs a damage inventory and restore pass before further work.

## Features (generic version, in progress)

- Recursive scan of WAV / MP3 / FLAC / OGG files in a chosen folder
- Custom categories (add / rename), multi-tagging at time points or whole-file
- Waveform display, search and filtering
- Keyboard shortcuts: A/D previous/next, Space pause/resume, S mark, Enter confirm and save, Up/Down select mark, Delete remove mark, number keys for categories, Ctrl+S save, Escape
- Export marks as JSON / CSV

## Origin

The tool started as a breakup-point marker for Assetto Corsa EVO SF25 engine samples (marking audible breakup by ear for later per-file repair) and is being generalized for arbitrary audio folders and categories.

## Current state (2026-12-17)

- SF25 marker version works and is in use for sample marking.
- Generic version: decoder, playback, hotkey and category tests self-reported PASS on 2026-12-16; delete-category test and user testing outstanding.
- On 2026-12-17 the generic version was broken by a web Instant model session; a read-only inventory of changed files and restore from the last good copy come before any further feature work.
