using System;
using System.Collections.Generic;
using System.Drawing;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Web.Script.Serialization;
using System.Windows.Forms;

namespace QuickAudioFileTagger
{
    public class Mark
    {
        public string category = "General";
        public bool whole;
        public double timeSeconds;
        public string note = "";
    }

    public class MarkRow
    {
        public string category = "General";
        public bool whole;
        public double timeSeconds;
        public string note = "";
        [ScriptIgnore]
        public bool saved = true;
    }

    public class Entry
    {
        public string filename, guid, rpmRange, throttle, group, samplePath;
        public double[] marks = new double[0];
        public List<MarkRow> markDetails = new List<MarkRow>();
        public bool noBreakup, completed;
        public string notes = "", markedAt = "";
        public double lastPosition;
        public string status
        {
            get
            {
                return completed ? "Reviewed" : noBreakup ? "Untagged" : markDetails.Count > 0 ? "Tagged" : "Pending";
            }
        }
    }

    public class MarksFile
    {
        public List<string> categories = new List<string>();
        public List<Entry> files = new List<Entry>();
    }

    public class WaveView : Control
    {
        public short[] LMin, LMax, RMin, RMax;
        public int PeakCount;
        public double Duration, Position;
        public List<MarkRow> Points = new List<MarkRow>();
        public int SelectedIndex = -1;
        public event Action<double> Seek;
        public WaveView()
        {
            DoubleBuffered = true;
            BackColor = Color.FromArgb(25, 28, 33);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            var g = e.Graphics;
            g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            int mid = Height / 2;
            if (LMin == null || RMin == null || PeakCount <= 0 || Width < 1)
            {
                using (var b = new SolidBrush(Color.FromArgb(150, 180, 195)))
                    g.DrawString("Loading waveform…", Font, b, 18, 18);
                return;
            }

            int band = Math.Max(1, (Height - 44) / 2), centerR = mid + mid / 2, n = Math.Min(PeakCount, Math.Min(LMin.Length, Math.Min(LMax.Length, Math.Min(RMin.Length, RMax.Length))));
            using (var p = new Pen(Color.FromArgb(65, 75, 88)))
                g.DrawLine(p, 0, mid, Width, mid);
            using (var f = new Font(Font.FontFamily, 9, FontStyle.Bold))
            using (var b = new SolidBrush(Color.FromArgb(155, 173, 190)))
            using (var savedLegendBrush = new SolidBrush(Color.FromArgb(73, 208, 167)))
            using (var unsavedLegendBrush = new SolidBrush(Color.FromArgb(255, 169, 77)))
            {
                g.DrawString("L", f, b, 8, 5);
                g.DrawString("R", f, b, 8, mid + 3);
                g.DrawString("● Saved tag", f, savedLegendBrush, Math.Max(70, Width - 245), 5);
                g.DrawString("┄ Unsaved tag", f, unsavedLegendBrush, Math.Max(70, Width - 125), 5);
            }

            using (var p = new Pen(Color.FromArgb(91, 192, 235), 1.2f))
                for (int x = 0; x < Width; x++)
                {
                    int a = x * n / Width, b = Math.Max(a + 1, (x + 1) * n / Width);
                    b = Math.Min(n, b);
                    short lo = Int16.MaxValue, hi = Int16.MinValue;
                    for (int j = a; j < b; j++)
                    {
                        if (LMin[j] < lo)
                            lo = LMin[j];
                        if (LMax[j] > hi)
                            hi = LMax[j];
                    }

                    g.DrawLine(p, x, mid / 2 - (int)(hi / 32768.0 * band * .42), x, mid / 2 - (int)(lo / 32768.0 * band * .42));
                }

            using (var p = new Pen(Color.FromArgb(113, 215, 167), 1.2f))
                for (int x = 0; x < Width; x++)
                {
                    int a = x * n / Width, b = Math.Max(a + 1, (x + 1) * n / Width);
                    b = Math.Min(n, b);
                    short lo = Int16.MaxValue, hi = Int16.MinValue;
                    for (int j = a; j < b; j++)
                    {
                        if (RMin[j] < lo)
                            lo = RMin[j];
                        if (RMax[j] > hi)
                            hi = RMax[j];
                    }

                    g.DrawLine(p, x, centerR - (int)(hi / 32768.0 * band * .42), x, centerR - (int)(lo / 32768.0 * band * .42));
                }

            int selectedX = -1;
            for (int i = 0; i < Points.Count; i++)
            {
                var mark = Points[i];
                int x = (int)(Duration > 0 ? mark.timeSeconds / Duration * Width : 0);
                x = Math.Max(0, Math.Min(Width - 1, x));
                if (i == SelectedIndex)
                {
                    selectedX = x;
                    using (var b = new SolidBrush(Color.FromArgb(38, 255, 220, 112)))
                    {
                        int left = Math.Max(0, x - 7), right = Math.Min(Width - 1, x + 7);
                        g.FillRectangle(b, left, 0, Math.Max(1, right - left + 1), Height);
                    }
                }

                using (var p = new Pen(mark.saved ? Color.FromArgb(73, 208, 167) : Color.FromArgb(255, 169, 77), mark.saved ? 2.5f : 3f))
                {
                    if (!mark.saved)
                        p.DashStyle = System.Drawing.Drawing2D.DashStyle.Dash;
                    g.DrawLine(p, x, 0, x, Height);
                }
            }

            int cursor = (int)(Duration > 0 ? Position / Duration * Width : 0);
            cursor = Math.Max(0, Math.Min(Width - 1, cursor));
            using (var p = new Pen(Color.White, 2))
                g.DrawLine(p, cursor, 0, cursor, Height);
            if (selectedX >= 0 && Height > 8)
            {
                int left = Math.Max(0, selectedX - 7), right = Math.Min(Width - 1, selectedX + 7);
                using (var p = new Pen(Color.FromArgb(255, 226, 126), 2.2f))
                    g.DrawRectangle(p, left, 3, Math.Max(1, right - left), Height - 7);
            }
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (Duration > 0 && Seek != null)
                Seek(Duration * Math.Max(0, Math.Min(1, (double)e.X / Width)));
        }
    }

    public class WaveData
    {
        public byte[] Pcm;
        public short[] LMin, LMax, RMin, RMax;
        public int SampleRate;
        public double Duration;
    }

    public partial class MainForm : Form
    {
        string Root, Json;
        byte[] preview;
        List<Entry> entries = new List<Entry>();
        Entry current;
        MarksFile data = new MarksFile();
        ListView list = new ListView();
        WaveView wave = new WaveView();
        TrackBar seek = new TrackBar(), volume = new TrackBar();
        Label time = new Label(), titleFile = new Label(), fileMeta = new Label(), saveState = new Label();
        System.Windows.Forms.Timer timer = new System.Windows.Forms.Timer();
        double pos;
        int sampleRate, waveLoadGeneration;
        string opened = "", playbackTemp = "";
        bool mciOpen, playbackEnded;
        bool loop, dirty, loadingNote, currentPersisted, pendingLoopPlayback, pendingLoopPause;
        TextBox note = new TextBox(), search = new TextBox();
        ListBox markList = new ListBox();
        bool loadingMarks;
        WaveData waveData;
        IntPtr waveOutHandle = IntPtr.Zero, loopHeaderTail = IntPtr.Zero, loopHeaderRepeat = IntPtr.Zero;
        bool loopTailPrepared, loopRepeatPrepared, loopPaused;
        GCHandle loopPcmPin;
        byte[] loopPcm;
        long loopClockStart;
        double loopStartPosition, loopElapsedBeforePause;
        [DllImport("winmm.dll", CharSet = CharSet.Auto)]
        static extern int mciSendString(string cmd, StringBuilder ret, int cap, IntPtr cb);
        [DllImport("winmm.dll", CharSet = CharSet.Auto)]
        static extern bool mciGetErrorString(int code, StringBuilder text, int length);
        [StructLayout(LayoutKind.Sequential)]
        struct WaveFormatEx
        {
            public ushort formatTag, channels;
            public uint samplesPerSecond, averageBytesPerSecond;
            public ushort blockAlign, bitsPerSample, extraSize;
        }

        [StructLayout(LayoutKind.Sequential)]
        struct WaveHeader
        {
            public IntPtr data;
            public uint bufferLength, bytesRecorded;
            public IntPtr user;
            public uint flags, loops;
            public IntPtr next, reserved;
        }

        const uint WaveMapper = 0xffffffff, WaveFormatPcm = 1, WhdrBeginLoop = 4, WhdrEndLoop = 8;
        [DllImport("winmm.dll")]
        static extern uint waveOutOpen(out IntPtr handle, uint deviceId, ref WaveFormatEx format, IntPtr callback, IntPtr instance, uint flags);
        [DllImport("winmm.dll")]
        static extern uint waveOutPrepareHeader(IntPtr handle, IntPtr header, uint size);
        [DllImport("winmm.dll")]
        static extern uint waveOutWrite(IntPtr handle, IntPtr header, uint size);
        [DllImport("winmm.dll")]
        static extern uint waveOutPause(IntPtr handle);
        [DllImport("winmm.dll")]
        static extern uint waveOutRestart(IntPtr handle);
        [DllImport("winmm.dll")]
        static extern uint waveOutReset(IntPtr handle);
        [DllImport("winmm.dll")]
        static extern uint waveOutUnprepareHeader(IntPtr handle, IntPtr header, uint size);
        [DllImport("winmm.dll")]
        static extern uint waveOutClose(IntPtr handle);
        public MainForm(string folder)
        {
            Root = Path.GetFullPath(folder);
            Json = Path.Combine(Root, ".quick-audio", "marks.json");
            Text = "Quick Audio File Tagger · v0.1.2";
            Width = 1280;
            Height = 840;
            MinimumSize = new Size(1100, 760);
            KeyPreview = true;
            KeyDown += HandleFormKeyDown;
            Dependencies.Init();
            Build();
            LoadInventory();
            LoadMarks();
            BuildTags();
            RefreshList();
            SelectInitialFile();
            timer.Interval = 40;
            Shown += (s, e) => SelectCurrentRow();
            timer.Tick += (s, e) => Tick();
            timer.Start();
            FormClosing += (s, e) =>
            {
                if (!PermitSwitch() || !Stop())
                    e.Cancel = true;
            };
        }

        void AddButton(FlowLayoutPanel p, string label, Action action)
        {
            var x = StyledButton(label, Color.FromArgb(54, 65, 79));
            x.Click += (s, e) => action();
            p.Controls.Add(x);
        }

        void Build()
        {
            BackColor = Color.FromArgb(23, 27, 33);
            ForeColor = Color.FromArgb(226, 232, 240);
            Font = new Font("Segoe UI", 9);
            var split = new SplitContainer
            {
                Width = 1100,
                Dock = DockStyle.Fill,
                SplitterDistance = 390,
                BackColor = BackColor,
                FixedPanel = FixedPanel.Panel1
            };
            Controls.Add(split);
            Shown += (sender, args) =>
            {
                split.Panel1MinSize = 390;
                split.Panel2MinSize = 640;
                split.SplitterDistance = 440;
            };
            var left = new Panel
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(12)
            };
            split.Panel1.Controls.Add(left);
            var searchLabel = new Label
            {
                Text = "Audio files",
                Dock = DockStyle.Top,
                Height = 28,
                Font = new Font(Font, FontStyle.Bold),
                ForeColor = Color.White
            };
            left.Controls.Add(searchLabel);
            var searchBar = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 38,
                WrapContents = false
            };
            left.Controls.Add(searchBar);
            search.Width = 205;
            search.AccessibleName = "Search by relative path";
            searchBar.Controls.Add(search);
            var filter = new ComboBox
            {
                DropDownStyle = ComboBoxStyle.DropDownList,
                Width = 120,
                FlatStyle = FlatStyle.Flat
            };
            filterValue = filter;
            filter.Items.AddRange(new object[] { "All files", "Pending", "Tagged", "Untagged", "Reviewed" });
            filter.SelectedIndex = 0;
            searchBar.Controls.Add(filter);
            filter.SelectedIndexChanged += (s, e) => Filter((string)filter.SelectedItem);
            search.TextChanged += (s, e) => ApplyFilter((string)filterValue.SelectedItem);
            list.Dock = DockStyle.Fill;
            list.View = View.Details;
            list.FullRowSelect = true;
            list.MultiSelect = false;
            list.HideSelection = false;
            list.BorderStyle = BorderStyle.None;
            list.BackColor = Color.FromArgb(29, 34, 42);
            list.ForeColor = Color.FromArgb(220, 228, 238);
            list.Columns.Add("File", 197);
            list.Columns.Add("Format", 62);
            list.Columns.Add("Size", 70);
            list.Columns.Add("Type", 0);
            list.Columns.Add("Status", 86);
            left.Controls.Add(list);
            searchLabel.SendToBack();
            list.BringToFront();
            list.SelectedIndexChanged += (s, e) =>
            {
                if (list.SelectedItems.Count > 0)
                    Switch((Entry)list.SelectedItems[0].Tag);
            };
            var panel = split.Panel2;
            panel.BackColor = Color.FromArgb(23, 27, 33);
            var root = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 5,
                Padding = new Padding(16, 12, 16, 12),
                BackColor = panel.BackColor
            };
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 84));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 48));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 58));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 64));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 52));
            panel.Controls.Add(root);
            var head = new Panel
            {
                Dock = DockStyle.Fill
            };
            titleFile = new Label
            {
                Text = "Select an audio file",
                Dock = DockStyle.Top,
                Height = 26,
                Font = new Font(Font.FontFamily, 13, FontStyle.Bold),
                ForeColor = Color.White
            };
            fileMeta = new Label
            {
                Text = "Audio tags",
                Dock = DockStyle.Top,
                Height = 22,
                ForeColor = Color.FromArgb(153, 166, 183)
            };
            saveState.Text = "Unsaved";
            saveState.Dock = DockStyle.Top;
            saveState.Height = 24;
            saveState.Font = new Font(Font, FontStyle.Bold);
            saveState.Padding = new Padding(4, 3, 0, 0);
            saveState.ForeColor = Color.FromArgb(255, 169, 77);
            head.Controls.Add(saveState);
            head.Controls.Add(fileMeta);
            head.Controls.Add(titleFile);
            var actions = new FlowLayoutPanel
            {
                Dock = DockStyle.Right,
                Width = 430,
                WrapContents = false,
                FlowDirection = FlowDirection.LeftToRight,
                Padding = new Padding(0, 8, 0, 0)
            };
            head.Controls.Add(actions);
            actions.SendToBack();
            AddButton(actions, "▶ Play / Pause", Toggle);
            foreach (Button b in actions.Controls)
                b.BackColor = Color.FromArgb(43, 112, 174);
            AddButton(actions, "■ Stop", () => Stop());
            AddButton(actions, "S  Tag", AddMark);
            AddButton(actions, "↵ Review && Save", ConfirmAndSave);
            root.Controls.Add(head, 0, 0);
            var wavePanel = new Panel
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(0, 8, 0, 8),
                BackColor = Color.FromArgb(29, 34, 42)
            };
            wave.Dock = DockStyle.Fill;
            wave.BackColor = wavePanel.BackColor;
            wave.TabStop = true;
            wavePanel.Controls.Add(wave);
            root.Controls.Add(wavePanel, 0, 1);
            wave.Seek += (t) =>
            {
                pos = t;
                SeekAudio(t);
                RefreshWave();
            };
            var transport = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 5,
                RowCount = 1,
                Padding = new Padding(0, 8, 0, 0)
            };
            transport.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            transport.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 90));
            transport.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 75));
            transport.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 86));
            transport.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 150));
            seek.Dock = DockStyle.Fill;
            transport.Controls.Add(seek, 0, 0);
            seek.Scroll += (s, e) =>
            {
                if (current != null)
                {
                    pos = seek.Value / 1000.0 * wave.Duration;
                    UpdateCurrent();
                    SeekAudio(pos);
                    RefreshWave();
                }
            };
            time.Dock = DockStyle.Fill;
            time.TextAlign = ContentAlignment.MiddleCenter;
            time.Font = new Font("Segoe UI", 11, FontStyle.Bold);
            time.ForeColor = Color.White;
            transport.Controls.Add(time, 1, 0);
            var loopBox = new CheckBox
            {
                Text = "Loop",
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleCenter
            };
            transport.Controls.Add(loopBox, 2, 0);
            loopBox.CheckedChanged += (s, e) => SetLoopMode(loopBox.Checked);
            var volLabel = new Label
            {
                Text = "Volume",
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleRight,
                ForeColor = Color.FromArgb(180, 190, 203)
            };
            transport.Controls.Add(volLabel, 3, 0);
            volume.Minimum = 0;
            volume.Maximum = 100;
            volume.Value = 80;
            volume.Dock = DockStyle.Fill;
            transport.Controls.Add(volume, 4, 0);
            volume.Scroll += (s, e) =>
            {
                if (waveOutHandle != IntPtr.Zero)
                {
                    UpdateLoopPosition();
                    bool wasPaused = loopPaused;
                    if (StopWaveOutput())
                    {
                        StartLoopPlayback(pos);
                        if (wasPaused)
                            PauseLoopPlayback();
                    }
                }
                else if (mciOpen)
                {
                    var mode = new StringBuilder(32);
                    if (MciQuery("status sf25 mode", mode) && mode.ToString() == "playing")
                        SeekAudio(pos);
                }
            };
            root.Controls.Add(transport, 0, 2);
            var keyHelp = new Label
            {
                Text = "A/D  Previous / next file     Ctrl+Home/End  First / last     Enter  Review and save     Ctrl+S  Save\nSpace  Play / pause     Esc  Stop     S  Add tag     Ctrl+←/→  Seek 1 s (add Shift for 0.1 s)\n↑/↓  Select tag     Delete  Remove selected tag     1–9  Apply category",
                Dock = DockStyle.Fill,
                ForeColor = Color.FromArgb(190, 205, 220),
                BackColor = Color.FromArgb(29, 34, 42),
                Padding = new Padding(8, 2, 4, 2),
                TextAlign = ContentAlignment.MiddleLeft
            };
            root.Controls.Add(keyHelp, 0, 3);
            var markPanel = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 2,
                Padding = new Padding(0, 10, 0, 0)
            };
            markPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 60));
            markPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 40));
            markPanel.RowStyles.Add(new RowStyle(SizeType.Absolute, 28));
            markPanel.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            var markTitle = new Label
            {
                Text = "Tags and notes",
                Font = new Font(Font, FontStyle.Bold),
                ForeColor = Color.White,
                Dock = DockStyle.Fill
            };
            markPanel.Controls.Add(markTitle, 0, 0);
            var noBreakHint = new Label
            {
                Text = "Check Whole file to tag the entire track.",
                ForeColor = Color.FromArgb(153, 166, 183),
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleRight
            };
            markPanel.Controls.Add(noBreakHint, 1, 0);
            markList.Dock = DockStyle.Fill;
            markList.DrawMode = DrawMode.OwnerDrawFixed;
            markList.ItemHeight = 24;
            markList.DrawItem += DrawMarkItem;
            markList.BackColor = Color.FromArgb(29, 34, 42);
            markList.ForeColor = Color.FromArgb(220, 228, 238);
            markPanel.Controls.Add(markList, 0, 1);
            var notePanel = new Panel
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(12, 0, 0, 0)
            };
            var noteLabel = new Label
            {
                Text = "Selected tag note",
                Dock = DockStyle.Top,
                Height = 22,
                ForeColor = Color.FromArgb(180, 190, 203)
            };
            notePanel.Controls.Add(noteLabel);
            note.Dock = DockStyle.Top;
            note.Height = 28;
            notePanel.Controls.Add(note);
            var del = new Button
            {
                Text = "Remove selected tag",
                Dock = DockStyle.Top,
                Height = 32,
                FlatStyle = FlatStyle.Flat
            };
            notePanel.Controls.Add(del);
            noteLabel.SendToBack();
            del.BringToFront();
            del.Click += (s, e) => DeleteSelectedMark();
            note.TextChanged += (s, e) =>
            {
                if (!loadingNote && current != null && markList.SelectedIndex >= 0)
                {
                    current.markDetails[markList.SelectedIndex].note = note.Text;
                    current.markDetails[markList.SelectedIndex].saved = false;
                    dirty = true;
                    markList.Invalidate();
                    UpdateSaveState();
                }
            };
            markList.SelectedIndexChanged += (s, e) =>
            {
                if (loadingMarks)
                    return;
                if (current == null)
                    return;
                int selected = markList.SelectedIndex;
                if (selected >= 0 && selected < current.markDetails.Count)
                {
                    loadingNote = true;
                    note.Text = current.markDetails[selected].note;
                    loadingNote = false;
                }
                else
                {
                    loadingNote = true;
                    note.Text = "";
                    loadingNote = false;
                }

                RefreshWave();
            };
            markPanel.Controls.Add(notePanel, 1, 1);
            root.Controls.Add(markPanel, 0, 4);
            UpdateSaveState();
            AttachShortcutPreviewHandlers(this);
        }

        Button StyledButton(string text, Color color)
        {
            return new Button
            {
                Text = text,
                BackColor = color,
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                AutoSize = true,
                Height = 32,
                Margin = new Padding(4, 0, 0, 0)
            };
        }

        void SelectInitialFile()
        {
            if (list.Items.Count == 0)
                return;
            Switch((Entry)list.Items[0].Tag);
            SelectCurrentRow();
        }

        void SelectCurrentRow()
        {
            if (current == null)
                return;
            for (int i = 0; i < list.Items.Count; i++)
                if (list.Items[i].Tag == current)
                {
                    list.Items[i].Selected = true;
                    list.Items[i].Focused = true;
                    list.EnsureVisible(i);
                    break;
                }

            FocusWaveArea();
        }

        void LoadInventory()
        {
            var dirs = new Stack<DirectoryInfo>();
            dirs.Push(new DirectoryInfo(Root));
            while (dirs.Count > 0)
            {
                var dir = dirs.Pop();
                foreach (var d in dir.GetDirectories())
                    if ((d.Attributes & FileAttributes.ReparsePoint) == 0 && d.Name != ".quick-audio")
                        dirs.Push(d);
                foreach (var f in dir.GetFiles())
                {
                    string ext = f.Extension.ToLowerInvariant();
                    if (!new[]
                    {
                        ".wav",
                        ".mp3",
                        ".ogg",
                        ".flac"
                    }.Contains(ext))
                        continue;
                    string key = f.FullName.Substring(Root.Length).TrimStart(Path.DirectorySeparatorChar);
                    entries.Add(new Entry { filename = key, guid = key, samplePath = key, rpmRange = ext.Substring(1), throttle = (f.Length / 1048576.0).ToString("0.0") + " MB", group = "" });
                }
            }

            entries = entries.OrderBy(x => x.filename, StringComparer.OrdinalIgnoreCase).ToList();
            if (entries.Count == 0)
                throw new IOException("No WAV, MP3, FLAC or OGG files found.");
        }

        void LoadMarks()
        {
            try
            {
                if (File.Exists(Json))
                {
                    data = new JavaScriptSerializer
                    {
                        MaxJsonLength = int.MaxValue
                    }.Deserialize<MarksFile>(File.ReadAllText(Json, Encoding.UTF8)) ?? new MarksFile();
                    var byPath = data.files.ToDictionary(z => z.guid, StringComparer.OrdinalIgnoreCase);
                    foreach (var x in entries)
                    {
                        Entry y;
                        byPath.TryGetValue(x.guid, out y);
                        if (y != null)
                        {
                            x.marks = y.marks ?? new double[0];
                            x.markDetails = (y.markDetails ?? new List<MarkRow>()).Select(m => new MarkRow { category = m.category, whole = m.whole, timeSeconds = m.timeSeconds, note = m.note }).OrderBy(m => m.timeSeconds).ToList();
                            if (x.markDetails.Count == 0)
                                x.markDetails = x.marks.Select(t => new MarkRow { timeSeconds = t, note = y.notes ?? "" }).ToList();
                            foreach (var m in x.markDetails)
                                m.saved = true;
                            x.noBreakup = y.noBreakup;
                            x.completed = y.completed;
                            x.notes = y.notes;
                            x.markedAt = y.markedAt;
                            x.lastPosition = y.lastPosition;
                            SyncMarks(x);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                throw new IOException("Could not load tags: " + ex.Message);
            }
        }

        void RefreshList()
        {
            ApplyFilter(activeFilter);
        }

        string activeFilter = "All files";
        ComboBox filterValue;
        void UpdateCurrent()
        {
            if (current != null)
            {
                current.lastPosition = pos;
                if (current.markDetails.Count > 0 && markList.SelectedIndex >= 0)
                    current.markDetails[markList.SelectedIndex].note = note.Text;
                SyncMarks(current);
            }
        }

        void Filter(string f)
        {
            ApplyFilter(f);
        }

        void ApplyFilter(string f)
        {
            activeFilter = f;
            list.BeginUpdate();
            list.Items.Clear();
            ListViewItem selected = null;
            foreach (var x in entries)
            {
                bool include = (tagFilter.SelectedIndex <= 0 || x.markDetails.Any(m => m.category == tagFilter.Text)) && (f == "All files" || (f == "Pending" && !x.completed && x.markDetails.Count == 0) || (f == "Tagged" && x.markDetails.Count > 0) || (f == "Untagged" && x.markDetails.Count == 0) || (f == "Reviewed" && x.completed)) && (String.IsNullOrWhiteSpace(search.Text) || x.filename.IndexOf(search.Text, StringComparison.OrdinalIgnoreCase) >= 0 || x.guid.IndexOf(search.Text, StringComparison.OrdinalIgnoreCase) >= 0);
                if (!include)
                    continue;
                var i = new ListViewItem(x.filename);
                i.Tag = x;
                i.SubItems.Add(x.rpmRange);
                i.SubItems.Add(x.throttle);
                i.SubItems.Add(x.group);
                i.SubItems.Add(x.status);
                list.Items.Add(i);
                if (x == current)
                    selected = i;
            }

            if (selected != null)
            {
                selected.Selected = true;
                selected.Focused = true;
            }

            list.EndUpdate();
        }

        bool PermitSwitch()
        {
            if (!dirty)
                return true;
            var r = MessageBox.Show("Save changes to this file?\nYes saves changes. No discards them. Cancel keeps this file open.", "Unsaved tags", MessageBoxButtons.YesNoCancel);
            if (r == DialogResult.Cancel)
                return false;
            if (r == DialogResult.Yes)
                return Save();
            RestoreCurrent();
            return true;
        }

        void Switch(Entry x)
        {
            if (current == x)
                return;
            if (!PermitSwitch())
            {
                SelectCurrentRow();
                return;
            }

            UpdateCurrent();
            if (!Stop())
                return;
            current = x;
            pos = Math.Max(0, x.lastPosition);
            playbackEnded = false;
            dirty = false;
            currentPersisted = data.files.Any(y => y.guid == x.guid);
            loadingNote = true;
            note.Text = "";
            loadingNote = false;
            titleFile.Text = x.filename;
            fileMeta.Text = "48 kHz preview · " + x.rpmRange + "    " + x.throttle + "    " + x.group;
            LoadWave(Path.Combine(Root, x.samplePath ?? x.filename));
            RefreshMarks();
            RefreshWave();
            UpdateSaveState();
            RefreshList();
        }

        void LoadWave(string path)
        {
            preview = null;
            opened = path;
            waveData = null;
            sampleRate = 0;
            wave.LMin = wave.LMax = wave.RMin = wave.RMax = null;
            wave.PeakCount = 0;
            wave.Duration = 0;
            wave.Invalidate();
            int version = System.Threading.Interlocked.Increment(ref waveLoadGeneration);
            if (!IsHandleCreated)
            {
                IntPtr unused = Handle;
            }

            System.Threading.ThreadPool.QueueUserWorkItem(delegate (object ignored)
            {
                WaveData decoded = null;
                Exception failure = null;
                byte[] buffer = null;
                try
                {
                    buffer = ConvertAudio(path, version);
                    if (buffer == null)
                        return;
                    decoded = DecodeWave(buffer, version);
                }
                catch (Exception ex)
                {
                    failure = ex;
                }

                if (IsDisposed || Disposing)
                    return;
                try
                {
                    BeginInvoke((MethodInvoker)delegate
                    {
                        if (IsDisposed || version != System.Threading.Interlocked.CompareExchange(ref waveLoadGeneration, 0, 0) || current == null || !String.Equals(opened, path, StringComparison.OrdinalIgnoreCase))
                            return;
                        if (failure != null)
                        {
                            pendingLoopPlayback = false;
                            MessageBox.Show("Could not load audio: " + failure.Message);
                            return;
                        }

                        if (decoded == null)
                            return;
                        preview = buffer;
                        waveData = decoded;
                        sampleRate = decoded.SampleRate;
                        wave.LMin = decoded.LMin;
                        wave.LMax = decoded.LMax;
                        wave.RMin = decoded.RMin;
                        wave.RMax = decoded.RMax;
                        wave.PeakCount = decoded.LMin.Length;
                        wave.Duration = decoded.Duration;
                        pos = Math.Min(pos, wave.Duration);
                        UpdatePositionDisplay();
                        RefreshWave();
                        if (pendingLoopPlayback && loop)
                        {
                            pendingLoopPlayback = false;
                            StartLoopPlayback(pos);
                            if (pendingLoopPause)
                            {
                                pendingLoopPause = false;
                                PauseLoopPlayback();
                            }
                        }
                    });
                }
                catch (ObjectDisposedException)
                {
                }
                catch (InvalidOperationException)
                {
                }
            });
        }

        WaveData DecodeWave(byte[] bytes, int version)
        {
            if (bytes.Length < 12 || Encoding.ASCII.GetString(bytes, 0, 4) != "RIFF" || Encoding.ASCII.GetString(bytes, 8, 4) != "WAVE")
                throw new InvalidDataException("Invalid RIFF/WAVE file.");
            int p = 12, channels = 0, bits = 0, format = 0, rate = 0, blockAlign = 0, dataStart = -1, dataLength = 0;
            while (p + 8 <= bytes.Length)
            {
                if (System.Threading.Interlocked.CompareExchange(ref waveLoadGeneration, 0, 0) != version)
                    return null;
                string id = Encoding.ASCII.GetString(bytes, p, 4);
                int n = BitConverter.ToInt32(bytes, p + 4), z = p + 8;
                if (n < 0 || z + (long)n > bytes.Length)
                    throw new InvalidDataException("Invalid WAV chunk length.");
                if (id == "fmt ")
                {
                    if (n < 16)
                        throw new InvalidDataException("WAV fmt chunk is too short.");
                    format = BitConverter.ToInt16(bytes, z);
                    channels = BitConverter.ToInt16(bytes, z + 2);
                    rate = BitConverter.ToInt32(bytes, z + 4);
                    blockAlign = BitConverter.ToInt16(bytes, z + 12);
                    bits = BitConverter.ToInt16(bytes, z + 14);
                }
                else if (id == "data" && dataStart < 0)
                {
                    dataStart = z;
                    dataLength = n;
                }

                p = z + n + (n & 1);
            }

            if (dataStart < 0 || format != 1 || channels != 2 || bits != 16 || rate != 48000 || blockAlign != 4 || dataLength < 4 || dataLength % 4 != 0)
                throw new InvalidDataException("Preview requires 48 kHz stereo PCM16 WAV.");
            byte[] pcm = new byte[dataLength];
            Buffer.BlockCopy(bytes, dataStart, pcm, 0, dataLength);
            int frames = dataLength / 4, bins = Math.Min(4096, frames);
            short[] lmin = new short[bins], lmax = new short[bins], rmin = new short[bins], rmax = new short[bins];
            for (int bin = 0; bin < bins; bin++)
            {
                if ((bin & 31) == 0 && System.Threading.Interlocked.CompareExchange(ref waveLoadGeneration, 0, 0) != version)
                    return null;
                // Multiply in 64 bits before division. The resulting indices fit in the PCM buffer.
                int start = (int)((long)bin * frames / bins);
                int end = (int)((long)(bin + 1) * frames / bins);
                if (end <= start)
                    end = start + 1;
                short lm = Int16.MaxValue, lx = Int16.MinValue, rm = Int16.MaxValue, rx = Int16.MinValue;
                for (int i = start; i < end; i++)
                {
                    int o = i * 4;
                    short l = (short)(pcm[o] | (pcm[o + 1] << 8)), r = (short)(pcm[o + 2] | (pcm[o + 3] << 8));
                    if (l < lm)
                        lm = l;
                    if (l > lx)
                        lx = l;
                    if (r < rm)
                        rm = r;
                    if (r > rx)
                        rx = r;
                }

                lmin[bin] = lm;
                lmax[bin] = lx;
                rmin[bin] = rm;
                rmax[bin] = rx;
            }

            return new WaveData
            {
                Pcm = pcm,
                LMin = lmin,
                LMax = lmax,
                RMin = rmin,
                RMax = rmax,
                SampleRate = rate,
                Duration = (double)frames / rate
            };
        }

        string PlaybackPath()
        {
            if (mciOpen)
                throw new IOException("The playback device is still in use. Cannot overwrite temporary audio.");
            if (!CleanupPlaybackTemp())
                throw new IOException("Playback stopped because the previous temporary file could not be removed.");
            byte[] bytes = (byte[])preview.Clone();
            int at = 12;
            bool foundData = false;
            while (at + 8 <= bytes.Length)
            {
                string id = Encoding.ASCII.GetString(bytes, at, 4);
                int size = BitConverter.ToInt32(bytes, at + 4), start = at + 8;
                if (size < 0 || start + (long)size > bytes.Length)
                    throw new Exception("Invalid WAV chunk length");
                if (id == "data")
                {
                    double gain = volume.Value / 100.0;
                    for (int i = start; i + 1 < start + size; i += 2)
                    {
                        short sample = BitConverter.ToInt16(bytes, i);
                        short scaled = (short)Math.Max(Int16.MinValue, Math.Min(Int16.MaxValue, Math.Round(sample * gain)));
                        byte[] v = BitConverter.GetBytes(scaled);
                        bytes[i] = v[0];
                        bytes[i + 1] = v[1];
                    }

                    foundData = true;
                    break;
                }

                at = start + size + (size & 1);
            }

            if (!foundData)
                throw new InvalidDataException("Missing WAV data chunk.");
            string p = Path.Combine(Path.GetTempPath(), Guid.NewGuid() + ".wav");
            using (var fs = new FileStream(p, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            {
                playbackTemp = p;
                fs.Write(bytes, 0, bytes.Length);
            }

            return p;
        }

        void ShowMciError(string command, int rc)
        {
            var message = new StringBuilder(256);
            mciGetErrorString(rc, message, message.Capacity);
            MessageBox.Show("Player error: " + message + " (MCI " + rc + ", " + command + ")", "Playback failed");
        }

        bool Mci(string command)
        {
            int rc = mciSendString(command, null, 0, IntPtr.Zero);
            if (rc == 0)
                return true;
            ShowMciError(command, rc);
            return false;
        }

        bool MciQuery(string command, StringBuilder result)
        {
            int rc = mciSendString(command, result, result.Capacity, IntPtr.Zero);
            if (rc == 0)
                return true;
            ShowMciError(command, rc);
            return false;
        }

        bool OpenAudio()
        {
            if (preview == null)
                return false;
            try
            {
                if (mciOpen && !Stop())
                    return false;
                if (!CleanupPlaybackTemp())
                    return false;
                string p = PlaybackPath();
                if (!Mci("open \"" + p + "\" type waveaudio alias sf25"))
                {
                    CleanupPlaybackTemp();
                    return false;
                }

                mciOpen = true;
                if (!Mci("set sf25 time format milliseconds"))
                {
                    Stop();
                    return false;
                }

                return true;
            }
            catch (Exception ex)
            {
                MessageBox.Show("Could not prepare audio: " + ex.Message, "Playback failed");
                if (mciOpen)
                    Stop();
                else
                    CleanupPlaybackTemp();
                return false;
            }
        }

        bool PlayFrom(double seconds)
        {
            var length = new StringBuilder(32);
            if (!MciQuery("status sf25 length", length))
            {
                Stop();
                return false;
            }

            int endMs;
            if (!Int32.TryParse(length.ToString(), NumberStyles.Integer, CultureInfo.InvariantCulture, out endMs) || endMs <= 0)
            {
                MessageBox.Show("MCI returned an invalid WAV duration: " + length, "Playback failed");
                Stop();
                return false;
            }

            int fromMs = (int)Math.Max(0, Math.Min(Math.Max(0, endMs - 1), Math.Round(Math.Max(0, seconds) * 1000.0, MidpointRounding.AwayFromZero)));
            if (!Mci("play sf25 from " + fromMs + " to " + endMs))
            {
                Stop();
                return false;
            }

            return true;
        }

        void Toggle()
        {
            if (preview == null)
                return;
            if (waveOutHandle != IntPtr.Zero)
            {
                if (loopPaused)
                    ResumeLoopPlayback();
                else
                    PauseLoopPlayback();
                return;
            }

            if (loop)
            {
                if (waveData == null)
                {
                    pendingLoopPlayback = true;
                    return;
                }

                StartLoopPlayback(pos);
                return;
            }

            string mode = "";
            if (mciOpen)
            {
                var sb = new StringBuilder(32);
                if (MciQuery("status sf25 mode", sb))
                    mode = sb.ToString();
                else if (!Stop())
                    return;
            }

            if (mode == "playing")
            {
                playbackEnded = false;
                if (!Mci("pause sf25"))
                    Stop();
            }
            else if (mode == "paused")
            {
                playbackEnded = false;
                if (!Mci("resume sf25"))
                    Stop();
            }
            else
            {
                bool restartFromBeginning = playbackEnded || (mode == "stopped" && IsPlaybackAtEnd());
                if (restartFromBeginning)
                {
                    pos = 0;
                    playbackEnded = false;
                    if (current != null)
                        current.lastPosition = 0;
                    UpdatePositionDisplay();
                    RefreshWave();
                }

                if (!Stop())
                    return;
                if (OpenAudio())
                    PlayFrom(pos);
            }
        }

        void SetLoopMode(bool enabled)
        {
            if (loop == enabled)
                return;
            loop = enabled;
            if (current == null)
                return;
            if (enabled && mciOpen)
            {
                var mode = new StringBuilder(32);
                if (!MciQuery("status sf25 mode", mode))
                    return;
                string state = mode.ToString();
                if (state != "playing" && state != "paused")
                    return;
                var p = new StringBuilder(32);
                if (MciQuery("status sf25 position", p))
                {
                    double ms;
                    if (Double.TryParse(p.ToString(), NumberStyles.Float, CultureInfo.InvariantCulture, out ms) && ms >= 0)
                        pos = ms / 1000.0;
                }

                bool wasPaused = state == "paused";
                if (!Stop())
                    return;
                StartLoopPlayback(pos);
                if (wasPaused)
                {
                    if (waveOutHandle != IntPtr.Zero)
                        PauseLoopPlayback();
                    else
                        pendingLoopPause = true;
                }
            }
            else if (!enabled && waveOutHandle != IntPtr.Zero)
            {
                UpdateLoopPosition();
                bool wasPaused = loopPaused;
                if (!StopWaveOutput())
                    return;
                if (OpenAudio() && PlayFrom(pos) && wasPaused)
                    Mci("pause sf25");
            }
        }

        byte[] ScalePcm(byte[] source, int percent)
        {
            if (percent >= 100)
                return source;
            byte[] scaled = (byte[])source.Clone();
            double gain = Math.Max(0, Math.Min(100, percent)) / 100.0;
            for (int i = 0; i + 1 < scaled.Length; i += 2)
            {
                short sample = (short)(scaled[i] | (scaled[i + 1] << 8));
                int value = (int)Math.Round(sample * gain, MidpointRounding.AwayFromZero);
                if (value > Int16.MaxValue)
                    value = Int16.MaxValue;
                if (value < Int16.MinValue)
                    value = Int16.MinValue;
                scaled[i] = (byte)(value & 255);
                scaled[i + 1] = (byte)((value >> 8) & 255);
            }

            return scaled;
        }

        void WaveOutError(string operation, uint code)
        {
            MessageBox.Show("Audio output error: " + operation + " (waveOut " + code + ")", "Playback failed");
        }

        bool StartLoopPlayback(double seconds)
        {
            if (waveData == null || waveData.Pcm == null)
            {
                pendingLoopPlayback = true;
                return false;
            }

            if (waveOutHandle != IntPtr.Zero && !StopWaveOutput())
                return false;
            if (mciOpen && !Stop())
                return false;
            byte[] pcm = ScalePcm(waveData.Pcm, volume.Value);
            if (pcm == null || pcm.Length < 4)
                return false;
            loopPcm = pcm;
            loopPcmPin = GCHandle.Alloc(loopPcm, GCHandleType.Pinned);
            var format = new WaveFormatEx
            {
                formatTag = (ushort)WaveFormatPcm,
                channels = 2,
                samplesPerSecond = (uint)sampleRate,
                averageBytesPerSecond = (uint)(sampleRate * 4),
                blockAlign = 4,
                bitsPerSample = 16,
                extraSize = 0
            };
            uint rc = waveOutOpen(out waveOutHandle, WaveMapper, ref format, IntPtr.Zero, IntPtr.Zero, 0);
            if (rc != 0)
            {
                waveOutHandle = IntPtr.Zero;
                WaveOutError("Open output device", rc);
                loopPcmPin.Free();
                loopPcm = null;
                return false;
            }

            uint headerSize = (uint)Marshal.SizeOf(typeof(WaveHeader));
            IntPtr basePtr = loopPcmPin.AddrOfPinnedObject();
            long frame = (long)Math.Round(Math.Max(0, seconds) * sampleRate, MidpointRounding.AwayFromZero);
            long rawOffset = frame * 4;
            int offset = (int)Math.Max(0, Math.Min(pcm.Length - 4, rawOffset));
            offset -= offset % 4;
            if (waveData.Duration > 0 && seconds >= waveData.Duration - 0.002)
            {
                seconds = 0;
                offset = 0;
            }

            if (offset > 0)
            {
                loopHeaderTail = Marshal.AllocHGlobal((int)headerSize);
                Marshal.StructureToPtr(new WaveHeader { data = IntPtr.Add(basePtr, offset), bufferLength = (uint)(pcm.Length - offset) }, loopHeaderTail, false);
                rc = waveOutPrepareHeader(waveOutHandle, loopHeaderTail, headerSize);
                if (rc != 0)
                {
                    WaveOutError("Prepare initial segment", rc);
                    StopWaveOutput();
                    return false;
                }

                loopTailPrepared = true;
            }

            loopHeaderRepeat = Marshal.AllocHGlobal((int)headerSize);
            Marshal.StructureToPtr(new WaveHeader { data = basePtr, bufferLength = (uint)pcm.Length, flags = WhdrBeginLoop | WhdrEndLoop, loops = UInt32.MaxValue }, loopHeaderRepeat, false);
            rc = waveOutPrepareHeader(waveOutHandle, loopHeaderRepeat, headerSize);
            if (rc != 0)
            {
                WaveOutError("Prepare loop buffer", rc);
                StopWaveOutput();
                return false;
            }

            loopRepeatPrepared = true;
            if (offset > 0)
            {
                rc = waveOutWrite(waveOutHandle, loopHeaderTail, headerSize);
                if (rc != 0)
                {
                    WaveOutError("Queue initial segment", rc);
                    StopWaveOutput();
                    return false;
                }
            }

            rc = waveOutWrite(waveOutHandle, loopHeaderRepeat, headerSize);
            if (rc != 0)
            {
                WaveOutError("Start loop buffer", rc);
                StopWaveOutput();
                return false;
            }

            loopStartPosition = seconds;
            loopElapsedBeforePause = 0;
            loopClockStart = Stopwatch.GetTimestamp();
            loopPaused = false;
            playbackEnded = false;
            pendingLoopPlayback = false;
            return true;
        }

        bool StopWaveOutput()
        {
            if (waveOutHandle == IntPtr.Zero)
                return true;
            uint size = (uint)Marshal.SizeOf(typeof(WaveHeader));
            uint reset = waveOutReset(waveOutHandle);
            if (reset != 0)
            {
                WaveOutError("Stop output", reset);
                return false;
            }

            if (loopHeaderRepeat != IntPtr.Zero)
            {
                if (loopRepeatPrepared)
                {
                    uint rc = waveOutUnprepareHeader(waveOutHandle, loopHeaderRepeat, size);
                    if (rc != 0)
                    {
                        WaveOutError("Release loop buffer", rc);
                        return false;
                    }

                    loopRepeatPrepared = false;
                }

                Marshal.FreeHGlobal(loopHeaderRepeat);
                loopHeaderRepeat = IntPtr.Zero;
            }

            if (loopHeaderTail != IntPtr.Zero)
            {
                if (loopTailPrepared)
                {
                    uint rc = waveOutUnprepareHeader(waveOutHandle, loopHeaderTail, size);
                    if (rc != 0)
                    {
                        WaveOutError("Release initial segment", rc);
                        return false;
                    }

                    loopTailPrepared = false;
                }

                Marshal.FreeHGlobal(loopHeaderTail);
                loopHeaderTail = IntPtr.Zero;
            }

            uint close = waveOutClose(waveOutHandle);
            if (close != 0)
            {
                WaveOutError("Close output device", close);
                return false;
            }

            waveOutHandle = IntPtr.Zero;
            if (loopPcmPin.IsAllocated)
                loopPcmPin.Free();
            loopPcm = null;
            loopPaused = false;
            loopElapsedBeforePause = 0;
            return true;
        }

        void UpdateLoopPosition()
        {
            if (waveOutHandle == IntPtr.Zero || loopPaused || waveData == null || waveData.Duration <= 0)
                return;
            double elapsed = loopElapsedBeforePause + (Stopwatch.GetTimestamp() - loopClockStart) / (double)Stopwatch.Frequency;
            double tail = Math.Max(0, waveData.Duration - loopStartPosition);
            if (elapsed < tail)
                pos = loopStartPosition + elapsed;
            else
            {
                double after = elapsed - tail;
                pos = after % waveData.Duration;
            }

            if (pos < 0)
                pos = 0;
            if (pos >= waveData.Duration)
                pos = 0;
        }

        void PauseLoopPlayback()
        {
            if (waveOutHandle == IntPtr.Zero || loopPaused)
                return;
            UpdateLoopPosition();
            double elapsed = (Stopwatch.GetTimestamp() - loopClockStart) / (double)Stopwatch.Frequency;
            uint rc = waveOutPause(waveOutHandle);
            if (rc != 0)
            {
                WaveOutError("Pause output", rc);
                return;
            }

            loopElapsedBeforePause += Math.Max(0, elapsed);
            loopPaused = true;
        }

        void ResumeLoopPlayback()
        {
            if (waveOutHandle == IntPtr.Zero || !loopPaused)
                return;
            uint rc = waveOutRestart(waveOutHandle);
            if (rc != 0)
            {
                WaveOutError("Resume output", rc);
                return;
            }

            loopClockStart = Stopwatch.GetTimestamp();
            loopPaused = false;
        }

        bool IsPlaybackAtEnd()
        {
            if (playbackEnded)
                return true;
            if (!mciOpen)
                return false;
            var position = new StringBuilder(32);
            var length = new StringBuilder(32);
            if (!MciQuery("status sf25 position", position) || !MciQuery("status sf25 length", length))
                return false;
            int positionMs, lengthMs;
            if (!Int32.TryParse(position.ToString(), NumberStyles.Integer, CultureInfo.InvariantCulture, out positionMs) || !Int32.TryParse(length.ToString(), NumberStyles.Integer, CultureInfo.InvariantCulture, out lengthMs) || lengthMs <= 0)
                return false;
            if (positionMs >= lengthMs - 2)
            {
                pos = wave.Duration > 0 ? wave.Duration : positionMs / 1000.0;
                return true;
            }

            if (positionMs >= 0)
                pos = positionMs / 1000.0;
            return false;
        }

        bool CleanupPlaybackTemp()
        {
            if (String.IsNullOrEmpty(playbackTemp))
                return true;
            try
            {
                if (File.Exists(playbackTemp))
                    File.Delete(playbackTemp);
                playbackTemp = "";
                return true;
            }
            catch (Exception ex)
            {
                MessageBox.Show("Cannot remove temporary playback file: " + playbackTemp + Environment.NewLine + ex.Message + ". Playback stopped. Old audio was not reused.", "Temporary file cleanup failed");
                return false;
            }
        }

        bool Stop()
        {
            pendingLoopPlayback = false;
            bool stopConfirmed = true;
            if (waveOutHandle != IntPtr.Zero)
            {
                UpdateLoopPosition();
                stopConfirmed = StopWaveOutput();
                if (!stopConfirmed)
                    return false;
            }

            if (mciOpen)
            {
                var mode = new StringBuilder(32);
                int rc = mciSendString("status sf25 mode", mode, mode.Capacity, IntPtr.Zero);
                if (rc == 0 && (mode.ToString() == "playing" || mode.ToString() == "paused"))
                    stopConfirmed = Mci("stop sf25");
                else if (rc != 0)
                {
                    ShowMciError("status sf25 mode", rc);
                    stopConfirmed = false;
                }

                if (!Mci("close sf25"))
                    return false;
                mciOpen = false;
            }

            bool deleted = CleanupPlaybackTemp();
            return stopConfirmed && deleted;
        }

        void SeekAudio(double t)
        {
            if (preview == null)
                return;
            playbackEnded = false;
            bool wasPaused = waveOutHandle != IntPtr.Zero && loopPaused;
            if (waveOutHandle != IntPtr.Zero)
            {
                if (!StopWaveOutput())
                    return;
                if (loop)
                {
                    StartLoopPlayback(t);
                    if (wasPaused)
                        PauseLoopPlayback();
                }
                else if (OpenAudio() && PlayFrom(t) && wasPaused)
                    Mci("pause sf25");
                return;
            }

            if (!Stop())
                return;
            if (loop)
            {
                StartLoopPlayback(t);
                return;
            }

            if (OpenAudio())
                PlayFrom(t);
        }

        void Tick()
        {
            if (current == null)
                return;
            if (waveOutHandle != IntPtr.Zero)
                UpdateLoopPosition();
            else if (mciOpen)
            {
                var mode = new StringBuilder(32);
                if (MciQuery("status sf25 mode", mode))
                {
                    if (mode.ToString() == "playing" || mode.ToString() == "paused")
                    {
                        var sb = new StringBuilder(32);
                        if (MciQuery("status sf25 position", sb))
                        {
                            double v;
                            if (double.TryParse(sb.ToString(), NumberStyles.Float, CultureInfo.InvariantCulture, out v) && v >= 0)
                                pos = v / 1000.0;
                        }

                        if (mode.ToString() == "playing")
                            playbackEnded = false;
                    }
                    else if (mode.ToString() == "stopped" && IsPlaybackAtEnd())
                    {
                        if (loop)
                        {
                            pos = 0;
                            playbackEnded = false;
                            current.lastPosition = 0;
                            if (!Stop())
                                return;
                            StartLoopPlayback(0);
                        }
                        else
                        {
                            pos = wave.Duration > 0 ? wave.Duration : pos;
                            playbackEnded = true;
                            if (!Stop())
                                return;
                        }
                    }
                }
            }

            current.lastPosition = pos;
            time.Text = pos.ToString("0.000", CultureInfo.InvariantCulture) + " s";
            seek.Maximum = 1000;
            seek.Value = (int)Math.Max(0, Math.Min(1000, wave.Duration > 0 ? pos / wave.Duration * 1000 : 0));
            wave.Position = pos;
            wave.Invalidate();
        }

        void AddMark()
        {
            if (current == null || Category == null || (!whole.Checked && preview == null))
                return;
            var added = new MarkRow
            {
                category = Category,
                whole = whole.Checked,
                timeSeconds = whole.Checked ? 0 : Math.Max(0, pos),
                note = "",
                saved = false
            };
            current.markDetails.Add(added);
            current.markDetails = current.markDetails.OrderBy(x => x.timeSeconds).ToList();
            int addedIndex = current.markDetails.IndexOf(added);
            SyncMarks();
            current.noBreakup = false;
            current.completed = false;
            current.markedAt = DateTime.Now.ToString("o");
            dirty = true;
            RefreshMarks(addedIndex);
            RefreshWave();
            UpdateSaveState();
            RefreshList();
        }

        void SyncMarks(Entry x = null)
        {
            if (x == null)
                x = current;
            if (x != null && x.markDetails.Count > 0)
                x.noBreakup = false;
            if (x != null)
                x.marks = x.markDetails.Where(m => !m.whole).Select(m => m.timeSeconds).ToArray();
        }

        void RefreshMarks()
        {
            RefreshMarks(-2);
        }

        void RefreshMarks(int selectedIndex)
        {
            int desired = selectedIndex == -2 ? (current == null ? -1 : current.markDetails.Count - 1) : selectedIndex;
            loadingMarks = true;
            markList.BeginUpdate();
            markList.Items.Clear();
            if (current != null)
            {
                foreach (var m in current.markDetails)
                    markList.Items.Add(m.category + " · " + (m.whole ? "Whole file" : m.timeSeconds.ToString("0.000", CultureInfo.InvariantCulture) + " s") + "    " + m.note);
            }

            if (desired >= 0 && desired < markList.Items.Count)
                markList.SelectedIndex = desired;
            else
                markList.SelectedIndex = -1;
            loadingNote = true;
            note.Text = markList.SelectedIndex >= 0 && current != null ? current.markDetails[markList.SelectedIndex].note : "";
            loadingNote = false;
            markList.EndUpdate();
            loadingMarks = false;
            markList.Invalidate();
        }

        void MoveMarkSelection(int delta)
        {
            if (current == null || current.markDetails.Count == 0)
                return;
            int index = markList.SelectedIndex;
            if (index < 0)
                index = delta > 0 ? 0 : current.markDetails.Count - 1;
            else
                index = Math.Max(0, Math.Min(current.markDetails.Count - 1, index + delta));
            if (index != markList.SelectedIndex)
                markList.SelectedIndex = index;
        }

        void DeleteSelectedMark()
        {
            if (current == null)
                return;
            int index = markList.SelectedIndex;
            if (index < 0 || index >= current.markDetails.Count)
                return;
            current.markDetails.RemoveAt(index);
            SyncMarks();
            current.completed = false;
            current.markedAt = DateTime.Now.ToString("o");
            dirty = true;
            int next = current.markDetails.Count == 0 ? -1 : Math.Min(index, current.markDetails.Count - 1);
            RefreshMarks(next);
            RefreshWave();
            RefreshList();
            UpdateSaveState();
        }

        void UpdatePositionDisplay()
        {
            time.Text = pos.ToString("0.000", CultureInfo.InvariantCulture) + " s";
            seek.Maximum = 1000;
            seek.Value = (int)Math.Max(0, Math.Min(1000, wave.Duration > 0 ? pos / wave.Duration * 1000 : 0));
        }

        void RefreshWave()
        {
            wave.Position = pos;
            wave.Points = current == null ? new List<MarkRow>() : current.markDetails.Where(m => !m.whole).ToList();
            wave.SelectedIndex = current == null || markList.SelectedIndex < 0 || markList.SelectedIndex >= current.markDetails.Count ? -1 : wave.Points.IndexOf(current.markDetails[markList.SelectedIndex]);
            wave.Invalidate();
        }

        void UpdateSaveState()
        {
            if (saveState == null)
                return;
            if (current == null)
            {
                saveState.Text = "No file selected";
                return;
            }

            bool unsaved = dirty || !currentPersisted;
            string kind = current.noBreakup ? "Untagged" : current.markDetails.Count > 0 ? "Tags: " + current.markDetails.Count : "No tags yet";
            saveState.Text = (unsaved ? "● Unsaved" : "✓ Saved") + " | " + kind + (current.completed ? "  /  Reviewed" : "");
            saveState.ForeColor = unsaved ? Color.FromArgb(255, 169, 77) : Color.FromArgb(73, 208, 167);
            saveState.BackColor = unsaved ? Color.FromArgb(58, 43, 27) : Color.FromArgb(28, 50, 44);
        }

        void DrawMarkItem(object sender, DrawItemEventArgs e)
        {
            if (e.Index < 0 || current == null || e.Index >= current.markDetails.Count)
                return;
            bool selected = (e.State & DrawItemState.Selected) != 0;
            var mark = current.markDetails[e.Index];
            Color back = selected ? Color.FromArgb(55, 69, 84) : Color.FromArgb(29, 34, 42);
            Color fore = mark.saved ? Color.FromArgb(73, 208, 167) : Color.FromArgb(255, 169, 77);
            using (var b = new SolidBrush(back))
                e.Graphics.FillRectangle(b, e.Bounds);
            string state = mark.saved ? "● Saved" : "┄ Unsaved";
            string text = mark.category + " · " + (mark.whole ? "Whole file" : mark.timeSeconds.ToString("0.000", CultureInfo.InvariantCulture) + " s") + "   " + state + (String.IsNullOrWhiteSpace(mark.note) ? "" : "   " + mark.note);
            TextRenderer.DrawText(e.Graphics, text, e.Font, e.Bounds, fore, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
            e.DrawFocusRectangle();
        }

        List<MarkRow> CloneMarks(IEnumerable<MarkRow> marks)
        {
            return marks.Select(m => new MarkRow { category = m.category, whole = m.whole, timeSeconds = m.timeSeconds, note = m.note, saved = true }).ToList();
        }

        Entry CloneEntry(Entry x)
        {
            return new Entry
            {
                filename = x.filename,
                guid = x.guid,
                rpmRange = x.rpmRange,
                throttle = x.throttle,
                group = x.group,
                samplePath = x.samplePath,
                marks = (double[])x.marks.Clone(),
                markDetails = CloneMarks(x.markDetails),
                noBreakup = x.noBreakup,
                completed = x.completed,
                notes = x.notes,
                markedAt = x.markedAt,
                lastPosition = x.lastPosition
            };
        }

        void RestoreCurrent()
        {
            if (current == null)
                return;
            var saved = data.files.FirstOrDefault(x => x.guid == current.guid);
            if (saved == null)
            {
                current.marks = new double[0];
                current.markDetails.Clear();
                current.noBreakup = false;
                current.completed = false;
                current.notes = "";
                current.markedAt = "";
                current.lastPosition = 0;
                currentPersisted = false;
            }
            else
            {
                current.marks = saved.marks == null ? new double[0] : (double[])saved.marks.Clone();
                current.markDetails = CloneMarks(saved.markDetails ?? new List<MarkRow>());
                current.noBreakup = saved.noBreakup;
                current.completed = saved.completed;
                current.notes = saved.notes;
                current.markedAt = saved.markedAt;
                current.lastPosition = saved.lastPosition;
                currentPersisted = true;
            }

            pos = current.lastPosition;
            dirty = false;
            RefreshMarks();
            RefreshWave();
            RefreshList();
            UpdateSaveState();
        }

        bool Save()
        {
            try
            {
                UpdateCurrent();
                Directory.CreateDirectory(Path.GetDirectoryName(Json));
                if (File.Exists(Json))
                    File.Copy(Json, Json + ".bak", true);
                var present = new HashSet<string>(entries.Select(x => x.guid), StringComparer.OrdinalIgnoreCase);
                var snapshot = new MarksFile
                {
                    categories = new List<string>(categories),
                    files = entries.Select(CloneEntry).Concat(data.files.Where(old => !present.Contains(old.guid))).ToList()
                };
                string json = new JavaScriptSerializer
                {
                    MaxJsonLength = int.MaxValue
                }.Serialize(snapshot);
                string tmp = Json + Guid.NewGuid();
                File.WriteAllText(tmp, json, new UTF8Encoding(false));
                if (File.Exists(Json))
                    File.Replace(tmp, Json, null);
                else
                    File.Move(tmp, Json);
                data = snapshot;
                currentPersisted = true;
                if (current != null)
                {
                    foreach (var m in current.markDetails)
                        m.saved = true;
                }

                dirty = false;
                RefreshMarks(markList.SelectedIndex);
                RefreshWave();
                RefreshList();
                UpdateSaveState();
                return true;
            }
            catch (Exception ex)
            {
                MessageBox.Show("Could not save tags: " + ex.Message, "Save failed");
                UpdateSaveState();
                return false;
            }
        }

        void ConfirmAndSave()
        {
            if (current == null)
                return;
            current.noBreakup = current.markDetails.Count == 0;
            current.completed = true;
            current.markedAt = DateTime.Now.ToString("o");
            dirty = true;
            Save();
        }

        void Navigate(int delta)
        {
            if (list.Items.Count == 0)
                return;
            int index = -1;
            for (int i = 0; i < list.Items.Count; i++)
                if (list.Items[i].Tag == current)
                {
                    index = i;
                    break;
                }

            int next = index < 0 ? (delta > 0 ? 0 : list.Items.Count - 1) : Math.Max(0, Math.Min(list.Items.Count - 1, index + delta));
            NavigateTo(next);
        }

        void NavigateTo(int index)
        {
            if (list.Items.Count == 0)
                return;
            index = Math.Max(0, Math.Min(list.Items.Count - 1, index));
            var target = (Entry)list.Items[index].Tag;
            if (target != current)
                Switch(target);
            for (int i = 0; i < list.Items.Count; i++)
                if (list.Items[i].Tag == current)
                {
                    list.Items[i].Selected = true;
                    list.Items[i].Focused = true;
                    list.EnsureVisible(i);
                    break;
                }

            FocusWaveArea();
        }

        void SeekRelative(double seconds)
        {
            if (current == null || wave.Duration <= 0)
                return;
            pos = Math.Max(0, Math.Min(wave.Duration, pos + seconds));
            UpdateCurrent();
            SeekAudio(pos);
            RefreshWave();
        }

        void FocusWaveArea()
        {
            if (wave != null && wave.Visible && wave.CanFocus)
                wave.Focus();
        }

        bool IsTextEntryFocused()
        {
            return tagFilter.DroppedDown || tags.DroppedDown || search.ContainsFocus || note.ContainsFocus || (filterValue != null && filterValue.ContainsFocus) || ActiveControl is TextBoxBase;
        }

        void AttachShortcutPreviewHandlers(Control parent)
        {
            parent.PreviewKeyDown += ShortcutPreviewKeyDown;
            foreach (Control child in parent.Controls)
                AttachShortcutPreviewHandlers(child);
        }

        void ShortcutPreviewKeyDown(object sender, PreviewKeyDownEventArgs e)
        {
            if (IsTextEntryFocused())
                return;
            switch (e.KeyCode)
            {
                case Keys.A:
                case Keys.D:
                case Keys.S:
                case Keys.Space:
                case Keys.Enter:
                case Keys.Escape:
                case Keys.Delete:
                case Keys.Up:
                case Keys.Down:
                case Keys.Home:
                case Keys.End:
                case Keys.Left:
                case Keys.Right:
                    e.IsInputKey = true;
                    break;
            }
        }

        void HandleFormKeyDown(object sender, KeyEventArgs e)
        {
            if (TryHandleShortcut(e.KeyData))
            {
                e.Handled = true;
                e.SuppressKeyPress = true;
            }
        }

        bool TryHandleShortcut(Keys keyData)
        {
            if (keyData == (Keys.Control | Keys.S))
            {
                Save();
                if (!IsTextEntryFocused())
                    FocusWaveArea();
                return true;
            }

            if (IsTextEntryFocused())
                return false;
            if (NumberTag(keyData))
                return true;
            switch (keyData)
            {
                case Keys.Up:
                    MoveMarkSelection(-1);
                    break;
                case Keys.Down:
                    MoveMarkSelection(1);
                    break;
                case Keys.Delete:
                    DeleteSelectedMark();
                    break;
                case Keys.A:
                    Navigate(-1);
                    break;
                case Keys.D:
                    Navigate(1);
                    break;
                case Keys.Space:
                    Toggle();
                    break;
                case Keys.S:
                    AddMark();
                    break;
                case Keys.Enter:
                    ConfirmAndSave();
                    break;
                case Keys.Escape:
                    Stop();
                    break;
                case Keys.Control | Keys.Home:
                    NavigateTo(0);
                    break;
                case Keys.Control | Keys.End:
                    NavigateTo(list.Items.Count - 1);
                    break;
                case Keys.Control | Keys.Left:
                    SeekRelative(-1);
                    break;
                case Keys.Control | Keys.Right:
                    SeekRelative(1);
                    break;
                case Keys.Control | Keys.Shift | Keys.Left:
                    SeekRelative(-0.1);
                    break;
                case Keys.Control | Keys.Shift | Keys.Right:
                    SeekRelative(0.1);
                    break;
                default:
                    return false;
            }

            FocusWaveArea();
            return true;
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (TryHandleShortcut(keyData))
                return true;
            return base.ProcessCmdKey(ref msg, keyData);
        }
    }

    static class Program
    {
        [STAThread]
        static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            try
            {
                var args = Environment.GetCommandLineArgs();
                string folder;
                using (var dialog = new FolderBrowserDialog
                {
                    Description = "Choose an audio folder",
                    ShowNewFolderButton = false
                }

                )
                {
                    if (args.Length > 1)
                        folder = args[1];
                    else
                    {
                        if (dialog.ShowDialog() != DialogResult.OK)
                            return;
                        folder = dialog.SelectedPath;
                    }
                }

                Application.Run(new MainForm(folder));
            }
            catch (Exception ex)
            {
                MessageBox.Show(ex.Message, "Startup failed");
            }
        }
    }
}
