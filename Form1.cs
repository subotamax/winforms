using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Windows.Forms;

namespace NotesApp
{
    // ─── Модель нотатки ────────────────────────────────────────────────────────
    public class Note
    {
        public Guid   Id       { get; set; } = Guid.NewGuid();
        public string Title    { get; set; } = "";
        public string Text     { get; set; } = "";
        public string Category { get; set; } = "Загальне";
        public DateTime CreatedAt { get; set; } = DateTime.Now;
    }

    // ─── Головна форма ─────────────────────────────────────────────────────────
    public partial class Form1 : Form
    {
        // --- Дані та шлях до файлу ---
        private List<Note> _notes = new();
        private Note?      _current = null;
        private bool       _isLoading = false;
        private readonly string _filePath =
            Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "notes.json");

        // --- Список категорій ---
        private readonly string[] _categories =
            { "Загальне", "Робота", "Особисте", "Навчання", "Ідеї" };

        // ══════════════════════════════════════════════════════════════════════
        //  КОНСТРУКТОР
        // ══════════════════════════════════════════════════════════════════════
        public Form1()
        {
            InitializeComponent();
            SetupForm();
            LoadNotes();
            RefreshList();
        }

        // ══════════════════════════════════════════════════════════════════════
        //  НАЛАШТУВАННЯ ФОРМИ (замінює дизайнер)
        // ══════════════════════════════════════════════════════════════════════
        private void SetupForm()
        {
            // --- Вікно ---
            Text          = "📝 Нотатки";
            Size          = new Size(900, 600);
            MinimumSize   = new Size(700, 450);
            Font          = new Font("Segoe UI", 10);
            BackColor     = Color.FromArgb(245, 246, 250);

            // ── ЛІВА ПАНЕЛЬ ───────────────────────────────────────────────────
            var leftPanel = new Panel
            {
                Dock      = DockStyle.Left,
                Width     = 280,
                Padding   = new Padding(10),
                BackColor = Color.FromArgb(235, 237, 245)
            };
            Controls.Add(leftPanel);

            // --- Пошук ---
            var lblSearch = new Label
            {
                Text     = "🔍 Пошук",
                Dock     = DockStyle.Top,
                Height   = 24,
                ForeColor = Color.FromArgb(80, 80, 100)
            };
            var txtSearch = new TextBox
            {
                Name        = "txtSearch",
                Dock        = DockStyle.Top,
                Height      = 30,
                PlaceholderText = "Назва або текст...",
                Margin      = new Padding(0, 0, 0, 6)
            };
            txtSearch.TextChanged += (s, e) => RefreshList();

            // --- Фільтр категорій ---
            var lblFilter = new Label
            {
                Text     = "📂 Категорія",
                Dock     = DockStyle.Top,
                Height   = 24,
                ForeColor = Color.FromArgb(80, 80, 100)
            };
            var cmbCategory = new ComboBox
            {
                Name          = "cmbCategory",
                Dock          = DockStyle.Top,
                DropDownStyle = ComboBoxStyle.DropDownList,
                Height        = 30
            };
            cmbCategory.Items.Add("Усі категорії");
            cmbCategory.Items.AddRange(_categories);
            cmbCategory.SelectedIndex = 0;
            cmbCategory.SelectedIndexChanged += (s, e) => RefreshList();

            // --- Список нотаток ---
            var lstNotes = new ListBox
            {
                Name          = "lstNotes",
                Dock          = DockStyle.Fill,
                DrawMode      = DrawMode.OwnerDrawFixed,
                ItemHeight    = 52,
                BorderStyle   = BorderStyle.None,
                BackColor     = Color.FromArgb(235, 237, 245)
            };
            lstNotes.DrawItem    += LstNotes_DrawItem;
            lstNotes.SelectedIndexChanged += LstNotes_SelectedIndexChanged;

            // --- Кнопки ---
            var btnPanel = new Panel { Dock = DockStyle.Bottom, Height = 44 };
            var btnNew = new Button
            {
                Name   = "btnNew",
                Text   = "＋ Нова",
                Width  = 100,
                Height = 36,
                Left   = 0,
                Top    = 4,
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(99, 102, 241),
                ForeColor = Color.White,
                Font      = new Font("Segoe UI", 10, FontStyle.Bold),
                Cursor    = Cursors.Hand
            };
            btnNew.FlatAppearance.BorderSize = 0;
            btnNew.Click += BtnNew_Click;

            var btnDelete = new Button
            {
                Name   = "btnDelete",
                Text   = "🗑 Видалити",
                Width  = 115,
                Height = 36,
                Left   = 108,
                Top    = 4,
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(239, 68, 68),
                ForeColor = Color.White,
                Cursor    = Cursors.Hand
            };
            btnDelete.FlatAppearance.BorderSize = 0;
            btnDelete.Click += BtnDelete_Click;

            btnPanel.Controls.AddRange(new Control[] { btnNew, btnDelete });

            // --- Статус ---
            var lblStatus = new Label
            {
                Name      = "lblStatus",
                Dock      = DockStyle.Bottom,
                Height    = 22,
                Text      = "Готово",
                ForeColor = Color.FromArgb(130, 130, 150),
                Font      = new Font("Segoe UI", 8)
            };

            // Додаємо у зворотньому порядку (Dock=Top іде знизу вгору)
            leftPanel.Controls.Add(lstNotes);
            leftPanel.Controls.Add(btnPanel);
            leftPanel.Controls.Add(lblStatus);
            leftPanel.Controls.Add(cmbCategory);
            leftPanel.Controls.Add(lblFilter);
            leftPanel.Controls.Add(txtSearch);
            leftPanel.Controls.Add(lblSearch);

            // ── ПРАВА ПАНЕЛЬ ──────────────────────────────────────────────────
            var rightPanel = new Panel
            {
                Dock    = DockStyle.Fill,
                Padding = new Padding(16)
            };
            Controls.Add(rightPanel);

            var lblTitle = new Label
            {
                Text  = "Назва",
                Dock  = DockStyle.Top,
                Height = 22,
                ForeColor = Color.FromArgb(80, 80, 100)
            };
            var txtTitle = new TextBox
            {
                Name      = "txtTitle",
                Dock      = DockStyle.Top,
                Height    = 32,
                Font      = new Font("Segoe UI", 12, FontStyle.Bold),
                PlaceholderText = "Введіть назву нотатки..."
            };
            txtTitle.TextChanged += Editor_Changed;

            var lblCat = new Label
            {
                Text  = "Категорія",
                Dock  = DockStyle.Top,
                Height = 22,
                ForeColor = Color.FromArgb(80, 80, 100)
            };
            var cmbEditCategory = new ComboBox
            {
                Name          = "cmbEditCategory",
                Dock          = DockStyle.Top,
                DropDownStyle = ComboBoxStyle.DropDownList,
                Height        = 30
            };
            cmbEditCategory.Items.AddRange(_categories);
            cmbEditCategory.SelectedIndex = 0;
            cmbEditCategory.SelectedIndexChanged += Editor_Changed;

            var lblDate = new Label
            {
                Name      = "lblDate",
                Dock      = DockStyle.Top,
                Height    = 22,
                Text      = "",
                ForeColor = Color.FromArgb(150, 150, 170),
                Font      = new Font("Segoe UI", 8)
            };

            var lblText = new Label
            {
                Text  = "Текст нотатки",
                Dock  = DockStyle.Top,
                Height = 22,
                ForeColor = Color.FromArgb(80, 80, 100)
            };
            var rtbText = new RichTextBox
            {
                Name        = "rtbText",
                Dock        = DockStyle.Fill,
                BorderStyle = BorderStyle.FixedSingle,
                Font        = new Font("Segoe UI", 11),
                PlaceholderText = "Починайте писати нотатку тут...",
                ScrollBars  = RichTextBoxScrollBars.Vertical
            };
            rtbText.TextChanged += Editor_Changed;

            var btnSave = new Button
            {
                Name   = "btnSave",
                Text   = "💾 Зберегти",
                Dock   = DockStyle.Bottom,
                Height = 38,
                FlatStyle = FlatStyle.Flat,
                BackColor = Color.FromArgb(34, 197, 94),
                ForeColor = Color.White,
                Font      = new Font("Segoe UI", 10, FontStyle.Bold),
                Cursor    = Cursors.Hand
            };
            btnSave.FlatAppearance.BorderSize = 0;
            btnSave.Click += BtnSave_Click;

            // Додаємо у зворотньому порядку
            rightPanel.Controls.Add(rtbText);
            rightPanel.Controls.Add(btnSave);
            rightPanel.Controls.Add(lblText);
            rightPanel.Controls.Add(lblDate);
            rightPanel.Controls.Add(cmbEditCategory);
            rightPanel.Controls.Add(lblCat);
            rightPanel.Controls.Add(txtTitle);
            rightPanel.Controls.Add(lblTitle);

            // ── ТАЙМЕР АВТОЗБЕРЕЖЕННЯ ─────────────────────────────────────────
            var autoSaveTimer = new Timer { Interval = 30_000 }; // 30 секунд
            autoSaveTimer.Tick += (s, e) =>
            {
                SaveCurrentNote();
                SaveAllNotes();
                SetStatus("Автозбережено о " + DateTime.Now.ToString("HH:mm:ss"));
            };
            autoSaveTimer.Start();
        }

        // ══════════════════════════════════════════════════════════════════════
        //  ДОПОМІЖНІ МЕТОДИ ПОШУКУ КОНТРОЛІВ
        // ══════════════════════════════════════════════════════════════════════
        private T? Find<T>(string name) where T : Control =>
            FindControl(Controls, name) as T;

        private Control? FindControl(Control.ControlCollection controls, string name)
        {
            foreach (Control c in controls)
            {
                if (c.Name == name) return c;
                var found = FindControl(c.Controls, name);
                if (found != null) return found;
            }
            return null;
        }

        private void SetStatus(string msg) =>
            (Find<Label>("lblStatus") ?? new Label()).Text = msg;

        // ══════════════════════════════════════════════════════════════════════
        //  СПИСОК НОТАТОК — ВІДОБРАЖЕННЯ
        // ══════════════════════════════════════════════════════════════════════
        private void LstNotes_DrawItem(object? sender, DrawItemEventArgs e)
        {
            if (e.Index < 0 || sender is not ListBox lb) return;
            var note = (Note)lb.Items[e.Index];
            bool selected = (e.State & DrawItemState.Selected) != 0;

            e.Graphics.FillRectangle(
                new SolidBrush(selected
                    ? Color.FromArgb(99, 102, 241)
                    : Color.FromArgb(235, 237, 245)),
                e.Bounds);

            // Назва
            e.Graphics.DrawString(
                note.Title.Length > 0 ? note.Title : "(без назви)",
                new Font("Segoe UI", 10, FontStyle.Bold),
                new SolidBrush(selected ? Color.White : Color.FromArgb(30, 30, 50)),
                new Rectangle(e.Bounds.X + 8, e.Bounds.Y + 6, e.Bounds.Width - 8, 20));

            // Категорія + дата
            e.Graphics.DrawString(
                $"{note.Category}  •  {note.CreatedAt:dd.MM.yyyy}",
                new Font("Segoe UI", 8),
                new SolidBrush(selected ? Color.FromArgb(200, 200, 255) : Color.FromArgb(130, 130, 160)),
                new Rectangle(e.Bounds.X + 8, e.Bounds.Y + 28, e.Bounds.Width - 8, 18));

            // Роздільник
            if (!selected)
                e.Graphics.DrawLine(Pens.LightGray,
                    e.Bounds.X, e.Bounds.Bottom - 1,
                    e.Bounds.Right, e.Bounds.Bottom - 1);
        }

        // ══════════════════════════════════════════════════════════════════════
        //  ОНОВЛЕННЯ СПИСКУ (пошук + фільтр)
        // ══════════════════════════════════════════════════════════════════════
        private void RefreshList()
        {
            var lst = Find<ListBox>("lstNotes");
            var txt = Find<TextBox>("txtSearch")?.Text.Trim().ToLower() ?? "";
            var cat = Find<ComboBox>("cmbCategory")?.SelectedItem?.ToString() ?? "Усі категорії";

            if (lst == null) return;

            var filtered = _notes.Where(n =>
                (cat == "Усі категорії" || n.Category == cat) &&
                (txt == "" || n.Title.ToLower().Contains(txt) || n.Text.ToLower().Contains(txt))
            ).ToList();

            lst.BeginUpdate();
            lst.Items.Clear();
            foreach (var n in filtered) lst.Items.Add(n);
            lst.EndUpdate();

            // Відновити вибір
            if (_current != null)
            {
                var idx = filtered.IndexOf(_current);
                if (idx >= 0) lst.SelectedIndex = idx;
            }
        }

        // ══════════════════════════════════════════════════════════════════════
        //  ВИБІР НОТАТКИ ЗІ СПИСКУ
        // ══════════════════════════════════════════════════════════════════════
        private void LstNotes_SelectedIndexChanged(object? sender, EventArgs e)
        {
            if (sender is not ListBox lst || lst.SelectedItem is not Note note) return;
            _current = note;
            LoadNoteToEditor(note);
        }

        private void LoadNoteToEditor(Note note)
        {
            _isLoading = true;
            if (Find<TextBox>("txtTitle") is TextBox tt)           tt.Text  = note.Title;
            if (Find<RichTextBox>("rtbText") is RichTextBox rt)    rt.Text  = note.Text;
            if (Find<Label>("lblDate") is Label ld)
                ld.Text = "Створено: " + note.CreatedAt.ToString("dd MMMM yyyy, HH:mm");
            if (Find<ComboBox>("cmbEditCategory") is ComboBox cb)
                cb.SelectedItem = note.Category;
            _isLoading = false;
        }

        // ══════════════════════════════════════════════════════════════════════
        //  ЗМІНА В РЕДАКТОРІ
        // ══════════════════════════════════════════════════════════════════════
        private void Editor_Changed(object? sender, EventArgs e)
        {
            if (_isLoading || _current == null) return;
            SetStatus("Є незбережені зміни...");
        }

        // ══════════════════════════════════════════════════════════════════════
        //  НОВА НОТАТКА
        // ══════════════════════════════════════════════════════════════════════
        private void BtnNew_Click(object? sender, EventArgs e)
        {
            var note = new Note { Title = "Нова нотатка" };
            _notes.Insert(0, note);
            _current = note;
            RefreshList();
            LoadNoteToEditor(note);
            Find<TextBox>("txtTitle")?.Focus();
        }

        // ══════════════════════════════════════════════════════════════════════
        //  ЗБЕРЕГТИ ПОТОЧНУ НОТАТКУ
        // ══════════════════════════════════════════════════════════════════════
        private void BtnSave_Click(object? sender, EventArgs e)
        {
            SaveCurrentNote();
            SaveAllNotes();
            RefreshList();
            SetStatus("Збережено о " + DateTime.Now.ToString("HH:mm:ss"));
        }

        private void SaveCurrentNote()
        {
            if (_current == null) return;
            if (Find<TextBox>("txtTitle") is TextBox tt)
                _current.Title = tt.Text.Trim();
            if (Find<RichTextBox>("rtbText") is RichTextBox rt)
                _current.Text = rt.Text;
            if (Find<ComboBox>("cmbEditCategory") is ComboBox cb)
                _current.Category = cb.SelectedItem?.ToString() ?? "Загальне";
        }

        // ══════════════════════════════════════════════════════════════════════
        //  ВИДАЛИТИ НОТАТКУ
        // ══════════════════════════════════════════════════════════════════════
        private void BtnDelete_Click(object? sender, EventArgs e)
        {
            if (_current == null) return;
            if (MessageBox.Show($"Видалити нотатку «{_current.Title}»?",
                    "Підтвердження", MessageBoxButtons.YesNo, MessageBoxIcon.Warning)
                != DialogResult.Yes) return;

            _notes.Remove(_current);
            _current = null;

            // Очищаємо редактор
            if (Find<TextBox>("txtTitle") is TextBox tt)    tt.Text = "";
            if (Find<RichTextBox>("rtbText") is RichTextBox rt) rt.Text = "";
            if (Find<Label>("lblDate") is Label ld)         ld.Text = "";

            SaveAllNotes();
            RefreshList();
            SetStatus("Нотатку видалено");
        }

        // ══════════════════════════════════════════════════════════════════════
        //  ЗАВАНТАЖЕННЯ / ЗБЕРЕЖЕННЯ JSON
        // ══════════════════════════════════════════════════════════════════════
        private void LoadNotes()
        {
            try
            {
                if (!File.Exists(_filePath)) return;
                var json = File.ReadAllText(_filePath);
                _notes = JsonSerializer.Deserialize<List<Note>>(json) ?? new List<Note>();
            }
            catch
            {
                _notes = new List<Note>();
            }
        }

        private void SaveAllNotes()
        {
            try
            {
                var opts = new JsonSerializerOptions { WriteIndented = true };
                File.WriteAllText(_filePath, JsonSerializer.Serialize(_notes, opts));
            }
            catch (Exception ex)
            {
                MessageBox.Show("Помилка збереження: " + ex.Message, "Помилка",
                    MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        // --- Зберегти при закритті ---
        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            SaveCurrentNote();
            SaveAllNotes();
            base.OnFormClosing(e);
        }
    }
}
