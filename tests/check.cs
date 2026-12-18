using System;
using System.IO;
using System.Drawing;
using System.Linq;
using System.Collections;
using System.Reflection;
using System.Windows.Forms;
using System.Threading;

class Check
{
    static Form f;
    [System.Runtime.InteropServices.DllImport("user32.dll")]
    static extern IntPtr GetWindow(IntPtr handle, uint cmd);
    [System.Runtime.InteropServices.DllImport("user32.dll")]
    static extern IntPtr GetDlgItem(IntPtr handle, int id);
    [System.Runtime.InteropServices.DllImport("user32.dll")]
    static extern bool PostMessage(IntPtr handle, uint msg, IntPtr w, IntPtr l);
    static void ConfirmDelete(int answer)
    {
        IntPtr owner = f.Handle;
        ThreadPool.QueueUserWorkItem(delegate (object state)
        {
            for (int i = 0; i < 100; i++)
            {
                Thread.Sleep(20);
                IntPtr popup = GetWindow(owner, 6);
                if (popup != owner && popup != IntPtr.Zero && GetDlgItem(popup, 6) != IntPtr.Zero && GetDlgItem(popup, 7) != IntPtr.Zero)
                {
                    PostMessage(popup, 273, (IntPtr)answer, GetDlgItem(popup, answer));
                    return;
                }
            }
        });
        Run("DeleteCategory");
    }

    static object Get(object o, string name)
    {
        return o.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public).GetValue(o);
    }

    static object Field(string n)
    {
        return Get(f, n);
    }

    static object Run(string n, params object[] a)
    {
        return f.GetType().GetMethod(n, BindingFlags.NonPublic | BindingFlags.Instance).Invoke(f, a);
    }

    static void Assert(bool ok, string n)
    {
        if (!ok)
            throw new Exception(n);
        Console.WriteLine("PASS " + n);
    }

    static void Key(Keys k)
    {
        Assert((bool)Run("TryHandleShortcut", k), k.ToString());
    }

    static void WaitDecode()
    {
        for (int i = 0; i < 200 && Field("waveData") == null; i++)
        {
            Application.DoEvents();
            Thread.Sleep(10);
        }

        Assert(Field("waveData") != null, "decode");
    }

    static IList Rows()
    {
        return (IList)Get(Field("current"), "markDetails");
    }

    static void ShowLayout()
    {
        f.Opacity = 0;
        f.ShowInTaskbar = false;
        f.Show();
        Application.DoEvents();
        using (var b = new Bitmap(f.Width, f.Height))
        {
            f.DrawToBitmap(b, f.ClientRectangle);
            b.Save("layout.png");
        }
    }

    static void CheckWaveform(int frames)
    {
        // One opposite-polarity stereo impulse at the last frame detects truncation.
        using (var stream = new MemoryStream())
        using (var writer = new BinaryWriter(stream))
        {
            int size = frames * 4;
            writer.Write(System.Text.Encoding.ASCII.GetBytes("RIFF"));
            writer.Write(36 + size);
            writer.Write(System.Text.Encoding.ASCII.GetBytes("WAVEfmt "));
            writer.Write(16);
            writer.Write((short)1);
            writer.Write((short)2);
            writer.Write(48000);
            writer.Write(192000);
            writer.Write((short)4);
            writer.Write((short)16);
            writer.Write(System.Text.Encoding.ASCII.GetBytes("data"));
            writer.Write(size);
            stream.Position = 44 + size - 4;
            writer.Write((short)12000);
            writer.Write((short)-15000);
            var wave = Run("DecodeWave", stream.ToArray(), Field("waveLoadGeneration"));
            var left = (short[])Get(wave, "LMax");
            var right = (short[])Get(wave, "RMin");
            Assert(left.Length == 4096 && right.Length == 4096 &&
                left[4095] == 12000 && right[4095] == -15000 &&
                left.Take(4095).All(v => v == 0) && right.Take(4095).All(v => v == 0),
                "waveform final stereo frame " + frames);
        }
    }

    [STAThread]
    static void Main(string[] args)
    {
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        var t = Assembly.LoadFile(Path.GetFullPath(args[0])).GetType("QuickAudioFileTagger.MainForm");
        var root = Path.GetFullPath(args[1]);
        f = (Form)Activator.CreateInstance(t, root);
        WaitDecode();
        foreach (int frames in new[] { 524287, 524288, 524289, 576000, 2880000 })
            CheckWaveform(frames);
        ShowLayout();
        var list = (ListView)Field("list");
        Assert(list.Items.Count == 5, "inventory");
        ((TrackBar)Field("volume")).Value = 0;
        foreach (object x in (IList)Field("entries"))
        {
            Run("Switch", x);
            WaitDecode();
            var name = (string)Get(x, "filename");
            double sec = (double)Get(Field("waveData"), "Duration");
            Assert(Math.Abs(sec - 0.4) < (name.EndsWith("mp3") ? 0.08 : 0.02), name + " " + sec);
            Key(Keys.Space);
            Assert((bool)Field("mciOpen"), "MCI open");
            Key(Keys.Space);
            var mode = new System.Text.StringBuilder(64);
            Run("MciQuery", "status sf25 mode", mode);
            Assert(mode.ToString() == "paused", "paused");
            Key(Keys.Space);
            mode.Clear();
            Run("MciQuery", "status sf25 mode", mode);
            Assert(mode.ToString() == "playing", "resumed");
            Key(Keys.Escape);
            Assert(!(bool)Field("mciOpen"), "stop");
            f.GetType().GetField("pos", BindingFlags.NonPublic | BindingFlags.Instance).SetValue(f, 0.125);
            Key(Keys.S);
            ((TextBox)Field("note")).Text = name;
            Key(Keys.Control | Keys.S);
            Assert(Rows().Count == 1 && (double)Get(Rows()[0],"timeSeconds")==0.125, "point");
        }

        Run("SetLoopMode", true);
        Key(Keys.Space);
        Assert((IntPtr)Field("waveOutHandle") != IntPtr.Zero, "loop");
        Key(Keys.Space);
        Assert((bool)Field("loopPaused"), "loop pause");
        Key(Keys.Space);
        Key(Keys.Escape);
        Run("SetLoopMode", false);
        Run("ChangeCategory", null, "test");
        ((CheckBox)Field("whole")).Checked = true;
        Key(Keys.NumPad2);
        Assert(Rows().Count == 2 && (bool)Get(Rows()[0], "whole") || (Rows().Count == 2 && (bool)Get(Rows()[1], "whole")), "whole");
        Key(Keys.Enter);
        Run("ChangeCategory", "test", "renamed");
        ((ComboBox)Field("tagFilter")).SelectedIndex = 2;
        Assert(list.Items.Count == 1, "filter");
        ((ComboBox)Field("tagFilter")).SelectedIndex = 0;
        Assert(((string)Run("CsvText")).Contains("renamed"), "csv");
        Run("WriteExport", "verify.csv", true);
        Run("WriteExport", "verify.json", false);
        ConfirmDelete(7);
        Assert(Rows().Count == 2, "cancel category deletion");
        ConfirmDelete(6);
        Assert(Rows().Count == 1 && ((ComboBox)Field("tags")).Items.Count == 1, "delete category");
        ((CheckBox)Field("whole")).Checked = false;
        Key(Keys.D1);
        Key(Keys.Up);
        Key(Keys.Down);
        Key(Keys.Delete);
        Key(Keys.Enter);
        Assert(Rows().Count == 1, "delete assignment");
        Key(Keys.A);
        WaitDecode();
        Key(Keys.D);
        WaitDecode();
        ((TextBox)Field("search")).Text = "sub";
        Assert(list.Items.Count == 1, "search");
        ((TextBox)Field("search")).Clear();
        ((TextBox)Field("search")).Focus();
        Assert(!(bool)Run("TryHandleShortcut",Keys.D),"text input guard");
        Run("FocusWaveArea");
        File.WriteAllText("legacy.json", "{\"files\":[{\"filename\":\"a.mp3\",\"marks\":[0.12]},{\"filename\":\"b.ogg\",\"noBreakup\":true},{\"samplePath\":\"sub/play.wav\",\"markDetails\":[{\"timeSeconds\":0.234,\"note\":\"test\"}]}]}");
        Assert((int)Run("ImportLegacy", "legacy.json") == 3 && (int)Run("ImportLegacy", "legacy.json") == 0, "legacy and duplicate");
        f.Close();
        f = (Form)Activator.CreateInstance(t, root);
        WaitDecode();
        foreach (object x in (IList)Field("entries"))
        {
            string n = (string)Get(x, "filename");
            Assert(((IList)Get(x, "markDetails")).Cast<object>().Any(m => (string)Get(m, "note") == n), "reload " + n);
        }

        Assert(((ComboBox)Field("tags")).Items.Count == 3, "category persistence");
        f.Dispose();
        Console.WriteLine("DONE");
    }
}

