using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Security;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Xml;
using System.Xml.Linq;

namespace Fb2MergerPro // Якщо ваш проєкт має іншу назву — змініть це ім'я на своє
{
    /// <summary>
    /// Головне вікно програми для безпечного склеювання циклів книг формату FB2.
    /// </summary>
    public partial class Form1 : Form
    {
        [DllImport("shlwapi.dll", CharSet = CharSet.Unicode)]
        private static extern int StrCmpLogicalW(string psz1, string psz2);

        /// <summary>
        /// Елемент списку книг, що зберігає нормалізований повний шлях і відображає чисту назву файлу.
        /// </summary>
        private sealed class BookItem
        {
            public string FilePath { get; }
            public string FileName { get; }
            public bool ShowFolderDisambiguator { get; set; }

            public BookItem(string path)
            {
                FilePath = FileNameHelper.NormalizePath(path);
                FileName = Path.GetFileName(FilePath);
            }

            public override string ToString()
            {
                if (!ShowFolderDisambiguator)
                    return FileName;

                string? parent = Path.GetFileName(Path.GetDirectoryName(FilePath));
                return string.IsNullOrEmpty(parent) ? FileName : $"{FileName}  [{parent}]";
            }
        }

        // 1. Жодних операторів null! — усі контроли та ресурси ініціалізуються явно як readonly
        private readonly ListBox lstFiles = new ListBox();
        private readonly TextBox txtBookTitle = new TextBox();
        private readonly TextBox txtOutputFolder = new TextBox();
        private readonly Button btnAddFiles = new Button();
        private readonly Button btnSortNatural = new Button();
        private readonly Button btnMoveUp = new Button();
        private readonly Button btnMoveDown = new Button();
        private readonly Button btnRemove = new Button();
        private readonly Button btnClear = new Button();
        private readonly Button btnBrowseFolder = new Button();
        private readonly Button btnOpenFolder = new Button();
        private readonly Button btnMerge = new Button();
        private readonly Label lblStatus = new Label();
        private readonly Label lblTitle = new Label();
        private readonly Label lblList = new Label();
        private readonly Label lblFolder = new Label();
        private readonly Label lblLanguage = new Label();
        private readonly ComboBox cmbLanguage = new ComboBox();

        // Налаштування (мова інтерфейсу) та захист від циклу подій перемикача мови
        private readonly AppSettings _settings;
        private bool _applyingLanguage = false;

        // Список GDI-шрифтів для коректного звільнення пам'яті при закритті (Dispose Pattern)
        private readonly List<Font> _createdFonts = new List<Font>();

        // Стан для безпечного внутрішнього перетягування (Drag-and-Drop)
        private int _dragIndex = ListBox.NoMatches;
        private Point _dragStartPoint = Point.Empty;
        private bool _isDraggingInternal = false;

        // Стан автоматичної назви тому: ручна правка користувача має пріоритет над автопідстановкою
        private bool _titleManuallyEdited = false;
        private bool _settingAutoTitle = false;

        /// <summary>
        /// Ініціалізує головну форму, кодування та елементи інтерфейсу.
        /// </summary>
        public Form1()
        {
            InitializeComponent();
            Encoding.RegisterProvider(CodePagesEncodingProvider.Instance);

            _settings = AppSettings.Load();
            ApplyCulture(_settings.Language);

            SetupCustomUI();

            // Гарантоване звільнення створених GDI-шрифтів без конфлікту з Form1.Designer.cs
            this.FormClosed += (s, e) => DisposeCustomResources();
        }

        private Font CreateManagedFont(string family, float size, FontStyle style = FontStyle.Regular)
        {
            Font font = new Font(family, size, style);
            _createdFonts.Add(font);
            return font;
        }

        private void DisposeCustomResources()
        {
            foreach (Font font in _createdFonts)
            {
                font.Dispose();
            }
            _createdFonts.Clear();
        }

        /// <summary>Виставляє культуру поточного потоку (для всіх наступних звернень до AppStrings).</summary>
        private static void ApplyCulture(string languageCode)
        {
            CultureInfo culture = CultureInfo.GetCultureInfo(languageCode);
            System.Threading.Thread.CurrentThread.CurrentCulture = culture;
            System.Threading.Thread.CurrentThread.CurrentUICulture = culture;
        }

        /// <summary>
        /// Миттєво застосовує мову інтерфейсу без перезапуску: перепризначає тексти всіх контролів,
        /// оновлює статус і зберігає вибір у налаштуваннях.
        /// </summary>
        private void ApplyLanguage(string languageCode)
        {
            _applyingLanguage = true;
            try
            {
                ApplyCulture(languageCode);
                _settings.Language = languageCode;

                this.Text = AppStrings.Get("FormTitle");
                lblTitle.Text = AppStrings.Get("LblTitle");
                lblList.Text = AppStrings.Get("LblList");
                lblFolder.Text = AppStrings.Get("LblFolder");
                lblLanguage.Text = AppStrings.Get("LanguageLabel");
                btnAddFiles.Text = AppStrings.Get("BtnAddFiles");
                btnSortNatural.Text = AppStrings.Get("BtnSortNatural");
                btnMoveUp.Text = AppStrings.Get("BtnMoveUp");
                btnMoveDown.Text = AppStrings.Get("BtnMoveDown");
                btnRemove.Text = AppStrings.Get("BtnRemove");
                btnClear.Text = AppStrings.Get("BtnClear");
                btnBrowseFolder.Text = AppStrings.Get("BtnBrowseFolder");
                btnOpenFolder.Text = AppStrings.Get("BtnOpenFolder");
                btnMerge.Text = AppStrings.Get("BtnMerge");

                if (!_titleManuallyEdited)
                {
                    if (lstFiles.Items.Count > 0)
                    {
                        TryAutoFillTitle(((BookItem)lstFiles.Items[0]).FilePath);
                    }
                    else
                    {
                        SetAutoTitleText(AppStrings.Get("DefaultTitleText"));
                    }
                }

                if (lstFiles.Items.Count > 0)
                    UpdateStatus();
                else
                    lblStatus.Text = AppStrings.Get("StatusInitial");

                _settings.Save();
            }
            finally
            {
                _applyingLanguage = false;
            }
        }

        /// <summary>Програмно встановлює текст поля назви, не позначаючи його ручною правкою.</summary>
        private void SetAutoTitleText(string text)
        {
            _settingAutoTitle = true;
            try
            {
                txtBookTitle.Text = text;
            }
            finally
            {
                _settingAutoTitle = false;
            }
        }

        private void SetupCustomUI()
        {
            this.Text = AppStrings.Get("FormTitle");
            this.Size = new Size(720, 625);
            this.StartPosition = FormStartPosition.CenterScreen;
            this.FormBorderStyle = FormBorderStyle.FixedSingle;
            this.MaximizeBox = false;
            this.AllowDrop = true;

            // Тематичний значок вікна з вбудованого ресурсу (той самий .ico, що і в exe)
            string? iconResource = typeof(Form1).Assembly.GetManifestResourceNames()
                .FirstOrDefault(n => n.EndsWith("app.ico", StringComparison.OrdinalIgnoreCase));
            if (iconResource != null)
            {
                using Stream? iconStream = typeof(Form1).Assembly.GetManifestResourceStream(iconResource);
                if (iconStream != null)
                    this.Icon = new Icon(iconStream);
            }

            Font boldFont = CreateManagedFont("Segoe UI", 9.5f, FontStyle.Bold);
            Font regularFont = CreateManagedFont("Segoe UI", 10f);
            Font smallFont = CreateManagedFont("Segoe UI", 9.5f);
            Font statusFont = CreateManagedFont("Segoe UI", 9f);
            Font mergeBtnFont = CreateManagedFont("Segoe UI", 11f, FontStyle.Bold);

            lblTitle.Text = AppStrings.Get("LblTitle");
            lblTitle.Location = new Point(15, 15);
            lblTitle.AutoSize = true;
            lblTitle.Font = boldFont;

            txtBookTitle.Location = new Point(15, 38);
            txtBookTitle.Width = 670;
            txtBookTitle.Text = AppStrings.Get("DefaultTitleText");
            txtBookTitle.Font = regularFont;
            txtBookTitle.TextChanged += (s, e) =>
            {
                if (!_settingAutoTitle)
                    _titleManuallyEdited = true;
            };

            lblList.Text = AppStrings.Get("LblList");
            lblList.Location = new Point(15, 72);
            lblList.AutoSize = true;
            lblList.Font = boldFont;

            lstFiles.Location = new Point(15, 95);
            lstFiles.Size = new Size(515, 270);
            lstFiles.Font = regularFont;
            lstFiles.HorizontalScrollbar = true;
            lstFiles.AllowDrop = true;

            ConfigureButton(btnAddFiles, AppStrings.Get("BtnAddFiles"), new Point(540, 95), new Size(145, 35));
            ConfigureButton(btnSortNatural, AppStrings.Get("BtnSortNatural"), new Point(540, 140), new Size(145, 35));
            ConfigureButton(btnMoveUp, AppStrings.Get("BtnMoveUp"), new Point(540, 185), new Size(145, 35));
            ConfigureButton(btnMoveDown, AppStrings.Get("BtnMoveDown"), new Point(540, 230), new Size(145, 35));
            ConfigureButton(btnRemove, AppStrings.Get("BtnRemove"), new Point(540, 285), new Size(145, 35));
            ConfigureButton(btnClear, AppStrings.Get("BtnClear"), new Point(540, 330), new Size(145, 35));

            lblFolder.Text = AppStrings.Get("LblFolder");
            lblFolder.Location = new Point(15, 378);
            lblFolder.AutoSize = true;
            lblFolder.Font = boldFont;

            txtOutputFolder.Location = new Point(15, 402);
            txtOutputFolder.Width = 425;
            txtOutputFolder.ReadOnly = true;
            txtOutputFolder.BackColor = Color.White;
            txtOutputFolder.Text = Environment.GetFolderPath(Environment.SpecialFolder.Desktop);
            txtOutputFolder.Font = smallFont;

            ConfigureButton(btnBrowseFolder, AppStrings.Get("BtnBrowseFolder"), new Point(450, 400), new Size(135, 29));
            ConfigureButton(btnOpenFolder, AppStrings.Get("BtnOpenFolder"), new Point(595, 400), new Size(90, 29));

            ConfigureButton(btnMerge, AppStrings.Get("BtnMerge"), new Point(15, 445), new Size(670, 50));
            btnMerge.Font = mergeBtnFont;
            btnMerge.BackColor = Color.LightSteelBlue;

            lblStatus.Text = AppStrings.Get("StatusInitial");
            lblStatus.Location = new Point(15, 505);
            lblStatus.AutoSize = true;
            lblStatus.Font = statusFont;
            lblStatus.ForeColor = Color.DarkSlateGray;

            // Вибір мови інтерфейсу (випадаючий список із рідними назвами мов, знизу вікна)
            lblLanguage.Text = AppStrings.Get("LanguageLabel");
            lblLanguage.Location = new Point(15, 542);
            lblLanguage.AutoSize = true;
            lblLanguage.Font = statusFont;

            cmbLanguage.DropDownStyle = ComboBoxStyle.DropDownList;
            cmbLanguage.Location = new Point(110, 538);
            cmbLanguage.Width = 200;
            cmbLanguage.Font = smallFont;
            cmbLanguage.Items.AddRange(new object[]
            {
                "Українська", "English", "Русский", "Deutsch", "Français", "Español"
            });
            int savedIndex = Array.IndexOf(AppStrings.SupportedLanguages, _settings.Language);
            cmbLanguage.SelectedIndex = savedIndex >= 0 ? savedIndex : 0;
            cmbLanguage.SelectedIndexChanged += (s, e) =>
            {
                if (_applyingLanguage || cmbLanguage.SelectedIndex < 0)
                    return;
                ApplyLanguage(AppStrings.SupportedLanguages[cmbLanguage.SelectedIndex]);
            };

            // Прив'язка подій
            btnAddFiles.Click += BtnAddFiles_Click;
            btnSortNatural.Click += (s, e) => SortFilesNaturally();
            btnMoveUp.Click += (s, e) => MoveSelectedItem(-1);
            btnMoveDown.Click += (s, e) => MoveSelectedItem(1);
            btnRemove.Click += BtnRemove_Click;
            btnClear.Click += (s, e) => { lstFiles.Items.Clear(); UpdateStatus(); };
            btnBrowseFolder.Click += BtnBrowseFolder_Click;
            btnOpenFolder.Click += BtnOpenFolder_Click;
            btnMerge.Click += BtnMerge_Click;

            this.DragEnter += Form_DragEnter;
            this.DragDrop += Form_DragDrop;

            lstFiles.DragEnter += LstFiles_DragEnter;
            lstFiles.DragOver += LstFiles_DragOver;
            lstFiles.DragDrop += LstFiles_DragDrop;
            lstFiles.MouseDown += LstFiles_MouseDown;
            lstFiles.MouseMove += LstFiles_MouseMove;
            lstFiles.MouseUp += LstFiles_MouseUp;
            lstFiles.KeyDown += (s, e) => { if (e.KeyCode == Keys.Delete) BtnRemove_Click(null, EventArgs.Empty); };

            this.Controls.AddRange(new Control[] {
                lblTitle, txtBookTitle,
                lblList, lstFiles, btnAddFiles, btnSortNatural, btnMoveUp, btnMoveDown, btnRemove, btnClear,
                lblFolder, txtOutputFolder, btnBrowseFolder, btnOpenFolder,
                btnMerge, lblStatus, lblLanguage, cmbLanguage
            });
        }

        private static void ConfigureButton(Button btn, string text, Point location, Size size)
        {
            btn.Text = text;
            btn.Location = location;
            btn.Size = size;
        }

        // ================= DRAG AND DROP ТА СОРТУВАННЯ МИШКОЮ =================

        private void Form_DragEnter(object? sender, DragEventArgs e)
        {
            if (e.Data != null && e.Data.GetDataPresent(DataFormats.FileDrop))
                e.Effect = DragDropEffects.Copy;
        }

        private void Form_DragDrop(object? sender, DragEventArgs e)
        {
            if (e.Data?.GetData(DataFormats.FileDrop) is string[] droppedPaths)
                AddFilesFromPaths(droppedPaths);
        }

        private void LstFiles_MouseDown(object? sender, MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left)
            {
                _dragIndex = lstFiles.IndexFromPoint(e.Location);
                _dragStartPoint = e.Location;
            }
        }

        private void LstFiles_MouseMove(object? sender, MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left || _dragIndex == ListBox.NoMatches || _isDraggingInternal)
                return;

            Size dragSize = SystemInformation.DragSize;
            Rectangle dragRect = new Rectangle(
                _dragStartPoint.X - dragSize.Width / 2,
                _dragStartPoint.Y - dragSize.Height / 2,
                dragSize.Width,
                dragSize.Height);

            if (!dragRect.Contains(e.Location))
            {
                try
                {
                    _isDraggingInternal = true;
                    if (_dragIndex >= 0 && _dragIndex < lstFiles.Items.Count)
                    {
                        lstFiles.DoDragDrop(lstFiles.Items[_dragIndex], DragDropEffects.Move);
                    }
                }
                finally
                {
                    _isDraggingInternal = false;
                    _dragIndex = ListBox.NoMatches;
                }
            }
        }

        private void LstFiles_MouseUp(object? sender, MouseEventArgs e)
        {
            _dragIndex = ListBox.NoMatches;
        }

        private void LstFiles_DragEnter(object? sender, DragEventArgs e)
        {
            if (e.Data == null) return;

            if (e.Data.GetDataPresent(DataFormats.FileDrop))
                e.Effect = DragDropEffects.Copy;
            else if (e.Data.GetDataPresent(typeof(BookItem)))
                e.Effect = DragDropEffects.Move;
        }

        private void LstFiles_DragOver(object? sender, DragEventArgs e)
        {
            if (e.Data != null && e.Data.GetDataPresent(typeof(BookItem)))
                e.Effect = DragDropEffects.Move;
        }

        private void LstFiles_DragDrop(object? sender, DragEventArgs e)
        {
            if (e.Data == null) return;

            if (e.Data.GetDataPresent(DataFormats.FileDrop))
            {
                if (e.Data.GetData(DataFormats.FileDrop) is string[] droppedPaths)
                    AddFilesFromPaths(droppedPaths);
                return;
            }

            if (e.Data.GetDataPresent(typeof(BookItem)) && e.Data.GetData(typeof(BookItem)) is BookItem draggedItem)
            {
                Point point = lstFiles.PointToClient(new Point(e.X, e.Y));
                int targetIndex = lstFiles.IndexFromPoint(point);
                if (targetIndex == ListBox.NoMatches)
                    targetIndex = lstFiles.Items.Count - 1;

                int sourceIndex = lstFiles.Items.IndexOf(draggedItem);
                if (sourceIndex >= 0 && targetIndex >= 0 && sourceIndex != targetIndex)
                {
                    lstFiles.Items.RemoveAt(sourceIndex);
                    lstFiles.Items.Insert(targetIndex, draggedItem);
                    lstFiles.SelectedIndex = targetIndex;
                }
            }
        }

        // ================= ДОДАВАННЯ ФАЙЛІВ ТА УПРАВЛІННЯ СПИСКОМ =================

        private void AddFilesFromPaths(IEnumerable<string> paths)
        {
            List<string> fb2Files = new List<string>();
            List<string> accessErrors = new List<string>();

            foreach (string rawPath in paths)
            {
                if (string.IsNullOrWhiteSpace(rawPath)) continue;

                try
                {
                    string path = FileNameHelper.NormalizePath(rawPath);

                    if (Directory.Exists(path))
                    {
                        fb2Files.AddRange(Directory.EnumerateFiles(path, "*.fb2", SearchOption.TopDirectoryOnly));
                    }
                    else if (File.Exists(path) && path.EndsWith(".fb2", StringComparison.OrdinalIgnoreCase))
                    {
                        fb2Files.Add(path);
                    }
                }
                catch (UnauthorizedAccessException ex)
                {
                    accessErrors.Add($"{rawPath} {AppStrings.Get("AccessDeniedSuffix", ex.Message)}");
                }
                catch (IOException ex)
                {
                    accessErrors.Add($"{rawPath} {AppStrings.Get("AccessIoSuffix", ex.Message)}");
                }
                catch (SecurityException ex)
                {
                    accessErrors.Add($"{rawPath} {AppStrings.Get("AccessSecuritySuffix", ex.Message)}");
                }
            }

            if (accessErrors.Count > 0)
            {
                MessageBox.Show(
                    AppStrings.Get("SkippedFilesBody", string.Join("\n", accessErrors.Take(10))),
                    AppStrings.Get("SkippedFilesTitle"),
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);
            }

            if (fb2Files.Count == 0) return;

            fb2Files.Sort((a, b) => StrCmpLogicalW(Path.GetFileName(a), Path.GetFileName(b)));

            bool wasEmpty = lstFiles.Items.Count == 0;
            var existingPaths = lstFiles.Items.Cast<BookItem>()
                                        .Select(x => x.FilePath)
                                        .ToHashSet(StringComparer.OrdinalIgnoreCase);

            foreach (string file in fb2Files)
            {
                string normalized = FileNameHelper.NormalizePath(file);
                if (existingPaths.Add(normalized))
                {
                    lstFiles.Items.Add(new BookItem(normalized));
                }
            }

            RefreshDuplicateNameIndicators();

            if (wasEmpty && lstFiles.Items.Count > 0)
            {
                string firstFile = ((BookItem)lstFiles.Items[0]).FilePath;
                string? firstDir = Path.GetDirectoryName(firstFile);
                if (!string.IsNullOrEmpty(firstDir))
                    txtOutputFolder.Text = firstDir;

                // Автопідстановка рекомендованої назви тому з першої книги («<Назва циклу> - повний»)
                TryAutoFillTitle(firstFile);
            }

            UpdateStatus();
        }

        /// <summary>
        /// Підставляє рекомендовану назву тому («&lt;Назва циклу&gt; - повний») з першої книги,
        /// якщо користувач не редагував поле вручну. При невдачі лишає поточний текст.
        /// </summary>
        private void TryAutoFillTitle(string firstFilePath)
        {
            if (_titleManuallyEdited)
                return;

            string derived = Fb2Merger.DeriveOmnibusTitle(Fb2Loader.ReadBookTitle(firstFilePath));
            if (derived.Length == 0)
                return;

            SetAutoTitleText(derived);
        }

        private void RefreshDuplicateNameIndicators()
        {
            var allItems = lstFiles.Items.Cast<BookItem>().ToList();
            var duplicateNames = allItems.GroupBy(x => x.FileName, StringComparer.OrdinalIgnoreCase)
                                         .Where(g => g.Count() > 1)
                                         .Select(g => g.Key)
                                         .ToHashSet(StringComparer.OrdinalIgnoreCase);

            lstFiles.BeginUpdate();
            for (int i = 0; i < allItems.Count; i++)
            {
                bool shouldShowFolder = duplicateNames.Contains(allItems[i].FileName);
                if (allItems[i].ShowFolderDisambiguator != shouldShowFolder)
                {
                    allItems[i].ShowFolderDisambiguator = shouldShowFolder;
                    lstFiles.Items[i] = allItems[i];
                }
            }
            lstFiles.EndUpdate();
        }

        private void BtnAddFiles_Click(object? sender, EventArgs e)
        {
            using OpenFileDialog ofd = new OpenFileDialog
            {
                Filter = AppStrings.Get("OfdFilter"),
                Multiselect = true,
                Title = AppStrings.Get("OfdTitle")
            };

            if (ofd.ShowDialog() == DialogResult.OK)
            {
                AddFilesFromPaths(ofd.FileNames);
            }
        }

        private void SortFilesNaturally()
        {
            if (lstFiles.Items.Count < 2) return;

            var sorted = lstFiles.Items.Cast<BookItem>().ToList();
            sorted.Sort((a, b) =>
            {
                int cmp = StrCmpLogicalW(a.FileName, b.FileName);
                return cmp != 0 ? cmp : StrCmpLogicalW(a.FilePath, b.FilePath);
            });

            lstFiles.BeginUpdate();
            lstFiles.Items.Clear();
            foreach (var item in sorted)
                lstFiles.Items.Add(item);
            lstFiles.EndUpdate();

            lblStatus.Text = AppStrings.Get("SortedStatus");
        }

        private void MoveSelectedItem(int direction)
        {
            if (lstFiles.SelectedItem == null || lstFiles.SelectedIndex < 0) return;

            int newIndex = lstFiles.SelectedIndex + direction;
            if (newIndex < 0 || newIndex >= lstFiles.Items.Count) return;

            object selected = lstFiles.SelectedItem;
            lstFiles.Items.RemoveAt(lstFiles.SelectedIndex);
            lstFiles.Items.Insert(newIndex, selected);
            lstFiles.SelectedIndex = newIndex;
        }

        private void BtnRemove_Click(object? sender, EventArgs e)
        {
            int idx = lstFiles.SelectedIndex;
            if (idx >= 0)
            {
                lstFiles.Items.RemoveAt(idx);
                RefreshDuplicateNameIndicators();
                if (lstFiles.Items.Count > 0)
                    lstFiles.SelectedIndex = Math.Min(idx, lstFiles.Items.Count - 1);
                UpdateStatus();
            }
        }

        private void BtnBrowseFolder_Click(object? sender, EventArgs e)
        {
            using FolderBrowserDialog fbd = new FolderBrowserDialog
            {
                Description = AppStrings.Get("FolderBrowserDescription"),
                InitialDirectory = Directory.Exists(txtOutputFolder.Text) ? txtOutputFolder.Text : ""
            };

            if (fbd.ShowDialog() == DialogResult.OK)
            {
                txtOutputFolder.Text = fbd.SelectedPath;
            }
        }

        private void BtnOpenFolder_Click(object? sender, EventArgs e)
        {
            if (Directory.Exists(txtOutputFolder.Text))
            {
                Process.Start(new ProcessStartInfo
                {
                    FileName = txtOutputFolder.Text,
                    UseShellExecute = true
                });
            }
        }

        private void UpdateStatus()
        {
            lblStatus.Text = AppStrings.Get("StatusBookCount", lstFiles.Items.Count);
        }

        private void SetUiBusyState(bool isBusy)
        {
            txtBookTitle.ReadOnly = isBusy;
            btnMerge.Enabled = !isBusy;
            btnAddFiles.Enabled = !isBusy;
            btnSortNatural.Enabled = !isBusy;
            btnMoveUp.Enabled = !isBusy;
            btnMoveDown.Enabled = !isBusy;
            btnRemove.Enabled = !isBusy;
            btnClear.Enabled = !isBusy;
            btnBrowseFolder.Enabled = !isBusy;
            cmbLanguage.Enabled = !isBusy;
            lstFiles.Enabled = !isBusy;
            this.AllowDrop = !isBusy;
        }

        // ================= ОБРОБКА СКЛЕЮВАННЯ ТА ТИПІЗОВАНІ ВИНЯТКИ =================

        private async void BtnMerge_Click(object? sender, EventArgs e)
        {
            if (lstFiles.Items.Count < 2)
            {
                MessageBox.Show(AppStrings.Get("NeedAtLeast2Books"), AppStrings.Get("AttentionTitle"), MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            string outputDir = txtOutputFolder.Text.Trim();
            if (!Directory.Exists(outputDir))
            {
                MessageBox.Show(AppStrings.Get("OutputFolderMissing"), AppStrings.Get("ErrorTitle"), MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            // Створюємо незмінний знімок списку файлів (ReadOnlyCollection) для потокобезпеки (Пункт 7)
            ReadOnlyCollection<string> snapshotFiles = lstFiles.Items
                .Cast<BookItem>()
                .Select(x => x.FilePath)
                .ToList()
                .AsReadOnly();

            string rawTitle = txtBookTitle.Text.Trim();

            // Страховка: якщо назву не чіпали вручну, пере-деривувати її з поточної першої книги
            // (покриває видалення/пересортування першої книги після додавання файлів у список).
            if (!_titleManuallyEdited && snapshotFiles.Count > 0)
            {
                string derived = Fb2Merger.DeriveOmnibusTitle(Fb2Loader.ReadBookTitle(snapshotFiles[0]));
                if (derived.Length > 0)
                    rawTitle = derived;
            }

            if (rawTitle.Length == 0)
                rawTitle = AppStrings.Get("FallbackTitle");

            string outputFilePath;
            try
            {
                outputFilePath = FileNameHelper.BuildSafeOutputPath(outputDir, rawTitle, snapshotFiles);
            }
            catch (PathTooLongException ex)
            {
                MessageBox.Show(ex.Message, AppStrings.Get("PathTooLongTitle"), MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }
            catch (Exception ex)
            {
                MessageBox.Show(AppStrings.Get("FileNameErrorBody", ex.Message), AppStrings.Get("FileNameErrorTitle"), MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            if (File.Exists(outputFilePath))
            {
                var ask = MessageBox.Show(
                    AppStrings.Get("OverwriteQuestion", Path.GetFileName(outputFilePath)),
                    AppStrings.Get("OverwriteTitle"),
                    MessageBoxButtons.YesNo,
                    MessageBoxIcon.Question);

                if (ask != DialogResult.Yes) return;
            }

            try
            {
                SetUiBusyState(true);
                lblStatus.Text = AppStrings.Get("StatusMerging");

                ValidationReport report = await Task.Run(() => Fb2Merger.MergeAndSaveAtomically(snapshotFiles, outputFilePath, rawTitle));

                lblStatus.Text = AppStrings.Get("StatusDone", outputFilePath);
                string successMessage = AppStrings.Get("SuccessBase", outputFilePath);
                if (report.RemovedBrokenImageHrefs.Count > 0)
                {
                    string brokenList = string.Join(", ", report.RemovedBrokenImageHrefs);
                    successMessage += AppStrings.Get("BrokenImagesAppend", brokenList);
                    lblStatus.Text += AppStrings.Get("BrokenImagesStatusAppend", brokenList);
                }
                successMessage += AppStrings.Get("SuccessOpenFolderQuestion");

                var openAsk = MessageBox.Show(
                    successMessage,
                    AppStrings.Get("SuccessTitle"),
                    MessageBoxButtons.YesNo,
                    MessageBoxIcon.Information);

                if (openAsk == DialogResult.Yes)
                {
                    Process.Start("explorer.exe", $"/select,\"{outputFilePath}\"");
                }
            }
            // Специфічні блоки перехоплення винятків (Пункт 3)
            catch (XmlException xmlEx)
            {
                lblStatus.Text = AppStrings.Get("XmlStatus");
                MessageBox.Show(
                    AppStrings.Get("XmlBody", xmlEx.LineNumber, xmlEx.LinePosition, xmlEx.Message),
                    AppStrings.Get("XmlTitle"),
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
            catch (InvalidDataException dataEx)
            {
                lblStatus.Text = AppStrings.Get("DataStatus");
                MessageBox.Show(
                    AppStrings.Get("DataBody", dataEx.Message),
                    AppStrings.Get("DataTitle"),
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
            catch (UnauthorizedAccessException authEx)
            {
                lblStatus.Text = AppStrings.Get("AccessStatus");
                MessageBox.Show(
                    AppStrings.Get("AccessBody", authEx.Message),
                    AppStrings.Get("AccessTitle"),
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
            catch (IOException ioEx)
            {
                lblStatus.Text = AppStrings.Get("IoStatus");
                MessageBox.Show(
                    AppStrings.Get("IoBody", ioEx.Message),
                    AppStrings.Get("IoTitle"),
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
            catch (Exception ex)
            {
                lblStatus.Text = AppStrings.Get("GenericStatus");
                MessageBox.Show(
                    AppStrings.Get("GenericBody", ex.Message),
                    AppStrings.Get("ErrorTitle"),
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
            finally
            {
                SetUiBusyState(false);
            }
        }
    }
}
