using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;
using System.Collections.Generic;
using System.Web.Script.Serialization;

namespace QuickAudioFileTagger
{
    public partial class MainForm
    {
        readonly ComboBox tags = new ComboBox
        {
            Width = 155,
            DropDownStyle = ComboBoxStyle.DropDownList
        };
        readonly ComboBox tagFilter = new ComboBox
        {
            Width = 150,
            DropDownStyle = ComboBoxStyle.DropDownList
        };
        readonly CheckBox whole = new CheckBox
        {
            Text = "Whole file",
            AutoSize = true,
            Margin = new Padding(5, 7, 5, 0)
        };
        readonly List<string> categories = new List<string>();
        string Category
        {
            get
            {
                return (string)tags.SelectedItem;
            }
        }

        void BuildTags()
        {
            categories.AddRange((data.categories ?? new List<string>()).Concat(entries.SelectMany(x => x.markDetails.Select(m => m.category))).Where(x => !String.IsNullOrWhiteSpace(x)).Distinct());
            if (categories.Count == 0)
                categories.Add("General");
            var bar = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                AutoSize = true,
                Padding = new Padding(10, 6, 4, 6),
                BackColor = Color.FromArgb(36, 43, 54)
            };
            Controls.Add(bar);
            bar.Controls.Add(tags);
            bar.Controls.Add(whole);
            AddButton(bar, "New category", () => EditCategory(false));
            AddButton(bar, "Rename", () => EditCategory(true));
            AddButton(bar, "Delete category", DeleteCategory);
            bar.Controls.Add(new Label { Text = "Filter", AutoSize = true, Margin = new Padding(16, 8, 2, 0) });
            bar.Controls.Add(tagFilter);
            AddButton(bar, "Import legacy tags", ImportDialog);
            AddButton(bar, "Export JSON", () => Export(false));
            AddButton(bar, "Export CSV", () => Export(true));
            AddButton(bar, "Open folder", () =>
            {
                using (var d = new FolderBrowserDialog())
                {
                    if (d.ShowDialog() == DialogResult.OK && !String.Equals(Path.GetFullPath(d.SelectedPath), Root, StringComparison.OrdinalIgnoreCase))
                        System.Diagnostics.Process.Start(Application.ExecutablePath, "\"" + d.SelectedPath + "\"");
                }
            });
            ResetCategories(categories[0]);
            tagFilter.SelectedIndexChanged += (s, e) => RefreshList();
            tags.SelectionChangeCommitted += (s, e) => BeginInvoke((Action)FocusWaveArea);
            whole.CheckedChanged += (s, e) => FocusWaveArea();
        }

        void ResetCategories(string pick)
        {
            string prior = tagFilter.SelectedIndex > 0 ? tagFilter.Text : null;
            tags.Items.Clear();
            tags.Items.AddRange(categories.ToArray());
            tags.SelectedItem = pick;
            tagFilter.Items.Clear();
            tagFilter.Items.Add("All categories");
            tagFilter.Items.AddRange(categories.ToArray());
            tagFilter.SelectedIndex = categories.IndexOf(prior) + 1;
        }

        bool NumberTag(Keys key)
        {
            int i = (int)key - (int)Keys.D1;
            if (i < 0 || i > 8)
                i = (int)key - (int)Keys.NumPad1;
            if (i < 0 || i > 8 || i >= categories.Count)
                return false;
            tags.SelectedIndex = i;
            AddMark();
            FocusWaveArea();
            return true;
        }

        void EditCategory(bool rename)
        {
            using (var d = new Form
            {
                Text = rename ? "Rename category" : "New category",
                ClientSize = new Size(340, 90),
                StartPosition = FormStartPosition.CenterParent,
                FormBorderStyle = FormBorderStyle.FixedDialog
            }

            )
            {
                var input = new TextBox
                {
                    Left = 12,
                    Top = 12,
                    Width = 315,
                    Text = rename ? Category : "",
                    MaxLength = 64
                };
                var ok = new Button
                {
                    Text = "OK",
                    Left = 250,
                    Top = 46,
                    DialogResult = DialogResult.OK
                };
                d.Controls.Add(input);
                d.Controls.Add(ok);
                d.AcceptButton = ok;
                if (d.ShowDialog(this) != DialogResult.OK)
                    return;
                string name = input.Text.Trim();
                if (name.Length == 0 || categories.Contains(name, StringComparer.OrdinalIgnoreCase))
                {
                    MessageBox.Show("Enter a unique, non-empty category name.");
                    return;
                }

                ChangeCategory(rename ? Category : null, name);
            }
        }

        void DeleteCategory()
        {
            if (categories.Count == 1)
            {
                MessageBox.Show("Keep at least one category.");
                return;
            }

            int count = entries.SelectMany(x => x.markDetails).Count(m => m.category == Category);
            if (MessageBox.Show(this, "Delete “" + Category + "” and all associated tags (" + count + ")? This saves the project.", "Delete category", MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2) == DialogResult.Yes)
                ChangeCategory(Category, null);
        }

        void ChangeCategory(string old, string name)
        {
            UpdateCurrent();
            if (old == null)
                categories.Add(name);
            else
            {
                if (name == null)
                    categories.Remove(old);
                else
                    categories[categories.IndexOf(old)] = name;
                var present = new HashSet<string>(entries.Select(x => x.guid), StringComparer.OrdinalIgnoreCase);
                foreach (var x in entries.Concat(data.files.Where(y => !present.Contains(y.guid))))
                {
                    if (name == null)
                    {
                        if (x.markDetails.RemoveAll(m => m.category == old) > 0)
                            x.completed = false;
                    }
                    else
                        foreach (var m in x.markDetails.Where(m => m.category == old))
                            m.category = name;
                    SyncMarks(x);
                }
            }

            ResetCategories(name ?? categories[0]);
            RefreshMarks();
            dirty = true;
            Save();
            FocusWaveArea();
        }

        void ImportDialog()
        {
            using (var d = new OpenFileDialog
            {
                Filter = "JSON|*.json"
            }

            )
            {
                if (d.ShowDialog() != DialogResult.OK)
                    return;
                try
                {
                    int added = ImportLegacy(d.FileName);
                    MessageBox.Show("Tags added: " + added + ". Duplicate, missing and ambiguous matches were skipped.");
                }
                catch (Exception ex)
                {
                    MessageBox.Show(ex.Message);
                }
            }
        }

        int ImportLegacy(string path)
        {
            var legacy = new JavaScriptSerializer
            {
                MaxJsonLength = int.MaxValue
            }.Deserialize<MarksFile>(File.ReadAllText(path));
            int added = 0;
            UpdateCurrent();
            foreach (var y in legacy.files.Where(x => x != null))
            {
                string rel = (y.samplePath ?? y.filename ?? "").Replace('/', '\\');
                var x = entries.FirstOrDefault(z => String.Equals(z.filename, rel, StringComparison.OrdinalIgnoreCase));
                if (x == null)
                {
                    var hits = entries.Where(z => String.Equals(Path.GetFileName(z.filename), Path.GetFileName(y.filename ?? rel), StringComparison.OrdinalIgnoreCase)).ToList();
                    if (hits.Count != 1)
                        continue;
                    x = hits[0];
                }

                var rows = (y.markDetails ?? new List<MarkRow>()).Where(m => m != null).ToList();
                if (rows.Count == 0)
                    rows.AddRange((y.marks ?? new double[0]).Select(t => new MarkRow { timeSeconds = t, note = y.notes }));
                if (y.noBreakup)
                    rows.Add(new MarkRow { whole = true, note = y.notes });
                foreach (var m in rows)
                {
                    m.category = m.whole ? "SF25 No Breakup" : "SF25 Breakup";
                    if (m.timeSeconds < 0 || x.markDetails.Any(z => z.category == m.category && z.timeSeconds == m.timeSeconds && z.note == m.note))
                        continue;
                    if (!categories.Contains(m.category))
                        categories.Add(m.category);
                    x.markDetails.Add(m);
                    x.completed = false;
                    added++;
                }

                x.markDetails = x.markDetails.OrderBy(m => m.timeSeconds).ToList();
                SyncMarks(x);
            }

            if (added > 0)
            {
                RefreshMarks();
                ResetCategories(Category);
                dirty = true;
                if (!Save())
                    throw new IOException("Imported tags have not been saved.");
            }

            return added;
        }

        static string Quote(string s)
        {
            s = s ?? "";
            if ("=+-@".Contains(s.TrimStart().FirstOrDefault()))
                s = "'" + s;
            return "\"" + s.Replace("\"", "\"\"") + "\"";
        }

        string CsvText()
        {
            var b = new StringBuilder("file,category,scope,seconds,note\r\n");
            foreach (var x in entries)
            {
                if (x.markDetails.Count == 0)
                    b.AppendLine(Quote(x.filename) + ",,,,");
                foreach (var m in x.markDetails)
                    b.AppendLine(String.Join(",", Quote(x.filename), Quote(m.category), m.whole ? "file" : "point", m.whole ? "" : m.timeSeconds.ToString("R", CultureInfo.InvariantCulture), Quote(m.note)));
            }

            return b.ToString();
        }

        void WriteExport(string path, bool csv)
        {
            string ext = csv ? ".csv" : ".json";
            if (!String.Equals(Path.GetExtension(path), ext, StringComparison.OrdinalIgnoreCase) || String.Equals(Path.GetFullPath(path), Json, StringComparison.OrdinalIgnoreCase))
                throw new IOException("Choose a different file with the correct extension.");
            if (csv)
                File.WriteAllText(path, CsvText(), new UTF8Encoding(true));
            else
                File.Copy(Json, path, true);
        }

        void Export(bool csv)
        {
            string ext = csv ? "csv" : "json";
            using (var d = new SaveFileDialog
            {
                Filter = ext + "|*." + ext,
                FileName = "tags." + ext
            }

            )
            {
                if (d.ShowDialog() != DialogResult.OK || !Save())
                    return;
                try
                {
                    WriteExport(d.FileName, csv);
                }
                catch (Exception ex)
                {
                    MessageBox.Show(ex.Message);
                }
            }
        }
    }
}
