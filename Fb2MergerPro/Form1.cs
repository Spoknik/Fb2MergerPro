using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Drawing;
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

        private void SetupCustomUI()
        {
            this.Text = "FB2 Склеювач циклів (Pro)";
            this.Size = new Size(720, 585);
            this.StartPosition = FormStartPosition.CenterScreen;
            this.FormBorderStyle = FormBorderStyle.FixedSingle;
            this.MaximizeBox = false;
            this.AllowDrop = true;

            Font boldFont = CreateManagedFont("Segoe UI", 9.5f, FontStyle.Bold);
            Font regularFont = CreateManagedFont("Segoe UI", 10f);
            Font smallFont = CreateManagedFont("Segoe UI", 9.5f);
            Font statusFont = CreateManagedFont("Segoe UI", 9f);
            Font mergeBtnFont = CreateManagedFont("Segoe UI", 11f, FontStyle.Bold);

            Label lblTitle = new Label
            {
                Text = "1. Назва об'єднаного тому (відображатиметься у FBReader та в назві файлу):",
                Location = new Point(15, 15),
                AutoSize = true,
                Font = boldFont
            };

            txtBookTitle.Location = new Point(15, 38);
            txtBookTitle.Width = 670;
            txtBookTitle.Text = "Повне зібрання циклу";
            txtBookTitle.Font = regularFont;
            txtBookTitle.TextChanged += (s, e) =>
            {
                if (!_settingAutoTitle)
                    _titleManuallyEdited = true;
            };

            Label lblList = new Label
            {
                Text = "2. Книги по порядку (перетягніть файли сюди або змінюйте порядок мишкою):",
                Location = new Point(15, 72),
                AutoSize = true,
                Font = boldFont
            };

            lstFiles.Location = new Point(15, 95);
            lstFiles.Size = new Size(515, 270);
            lstFiles.Font = regularFont;
            lstFiles.HorizontalScrollbar = true;
            lstFiles.AllowDrop = true;

            ConfigureButton(btnAddFiles, "➕ Додати файли", new Point(540, 95), new Size(145, 35));
            ConfigureButton(btnSortNatural, "🔢 Сортувати (1..12)", new Point(540, 140), new Size(145, 35));
            ConfigureButton(btnMoveUp, "▲ Підняти вище", new Point(540, 185), new Size(145, 35));
            ConfigureButton(btnMoveDown, "▼ Опустити нижче", new Point(540, 230), new Size(145, 35));
            ConfigureButton(btnRemove, "❌ Видалити книгу", new Point(540, 285), new Size(145, 35));
            ConfigureButton(btnClear, "🗑 Очистити все", new Point(540, 330), new Size(145, 35));

            Label lblFolder = new Label
            {
                Text = "3. Папка, куди збережеться готова склеєна книга:",
                Location = new Point(15, 378),
                AutoSize = true,
                Font = boldFont
            };

            txtOutputFolder.Location = new Point(15, 402);
            txtOutputFolder.Width = 425;
            txtOutputFolder.ReadOnly = true;
            txtOutputFolder.BackColor = Color.White;
            txtOutputFolder.Text = Environment.GetFolderPath(Environment.SpecialFolder.Desktop);
            txtOutputFolder.Font = smallFont;

            ConfigureButton(btnBrowseFolder, "📁 Вибрати папку...", new Point(450, 400), new Size(135, 29));
            ConfigureButton(btnOpenFolder, "Відкрити", new Point(595, 400), new Size(90, 29));

            ConfigureButton(btnMerge, "📚 СКЛЕЇТИ КНИГИ В ОДИН ТОМ FB2", new Point(15, 445), new Size(670, 50));
            btnMerge.Font = mergeBtnFont;
            btnMerge.BackColor = Color.LightSteelBlue;

            lblStatus.Text = "Перетягніть файли .fb2 або цілу папку з книгами у вікно програми.";
            lblStatus.Location = new Point(15, 505);
            lblStatus.AutoSize = true;
            lblStatus.Font = statusFont;
            lblStatus.ForeColor = Color.DarkSlateGray;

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
                btnMerge, lblStatus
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
                    accessErrors.Add($"{rawPath} (Немає прав доступу: {ex.Message})");
                }
                catch (IOException ex)
                {
                    accessErrors.Add($"{rawPath} (Помилка читання диска: {ex.Message})");
                }
                catch (SecurityException ex)
                {
                    accessErrors.Add($"{rawPath} (Обмеження безпеки: {ex.Message})");
                }
            }

            if (accessErrors.Count > 0)
            {
                MessageBox.Show(
                    "Деякі папки або файли пропущено:\n\n" + string.Join("\n", accessErrors.Take(10)),
                    "Попередження файлової системи",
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

            _settingAutoTitle = true;
            try
            {
                txtBookTitle.Text = derived;
            }
            finally
            {
                _settingAutoTitle = false;
            }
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
                Filter = "Книги FB2 (*.fb2)|*.fb2|Усі файли (*.*)|*.*",
                Multiselect = true,
                Title = "Виберіть книги циклу"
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

            lblStatus.Text = "Список відсортовано за номерами книг (1 -> 2 -> ... -> 12).";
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
                Description = "Виберіть папку, куди буде збережено склеєну книгу",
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
            lblStatus.Text = $"У списку книг: {lstFiles.Items.Count} шт. Перевірте їхню послідовність перед склеюванням.";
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
            lstFiles.Enabled = !isBusy;
            this.AllowDrop = !isBusy;
        }

        // ================= ОБРОБКА СКЛЕЮВАННЯ ТА ТИПІЗОВАНІ ВИНЯТКИ =================

        private async void BtnMerge_Click(object? sender, EventArgs e)
        {
            if (lstFiles.Items.Count < 2)
            {
                MessageBox.Show("Додайте щонайменше 2 книги у список!", "Увага", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            string outputDir = txtOutputFolder.Text.Trim();
            if (!Directory.Exists(outputDir))
            {
                MessageBox.Show("Вказана папка для збереження не існує. Виберіть коректну папку.", "Помилка", MessageBoxButtons.OK, MessageBoxIcon.Warning);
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
                rawTitle = "Об'єднаний_цикл";

            string outputFilePath;
            try
            {
                outputFilePath = FileNameHelper.BuildSafeOutputPath(outputDir, rawTitle, snapshotFiles);
            }
            catch (PathTooLongException ex)
            {
                MessageBox.Show(ex.Message, "Занадто довгий шлях", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }
            catch (Exception ex)
            {
                MessageBox.Show($"Неможливо сформувати ім'я файлу:\n{ex.Message}", "Помилка імені", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            if (File.Exists(outputFilePath))
            {
                var ask = MessageBox.Show(
                    $"Файл «{Path.GetFileName(outputFilePath)}» вже існує в обраній папці.\nПерезаписати його?",
                    "Підтвердження перезапису",
                    MessageBoxButtons.YesNo,
                    MessageBoxIcon.Question);

                if (ask != DialogResult.Yes) return;
            }

            try
            {
                SetUiBusyState(true);
                lblStatus.Text = "Виконується перевірка структури, склеювання книг та валідація... Зачекайте.";

                ValidationReport report = await Task.Run(() => Fb2Merger.MergeAndSaveAtomically(snapshotFiles, outputFilePath, rawTitle));

                lblStatus.Text = $"Готово! Файл успішно збережено: {outputFilePath}";
                string successMessage = $"Книги успішно об'єднано в один том!\n\nФайл: {outputFilePath}";
                if (report.RemovedBrokenImageHrefs.Count > 0)
                {
                    string brokenList = string.Join(", ", report.RemovedBrokenImageHrefs);
                    successMessage += $"\n\nУвага: видалено биті посилання на зображення (відсутній відповідний <binary>): {brokenList}";
                    lblStatus.Text += $" Увага: видалено биті зображення: {brokenList}";
                }
                successMessage += "\n\nВідкрити папку з готовою книгою?";

                var openAsk = MessageBox.Show(
                    successMessage,
                    "Успішно склеєно",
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
                lblStatus.Text = "Помилка XML-розмітки в одній із книг.";
                MessageBox.Show(
                    $"Помилка синтаксису XML у вхідному файлі (рядок {xmlEx.LineNumber}, позиція {xmlEx.LinePosition}):\n\n{xmlEx.Message}",
                    "Пошкоджений XML у книзі FB2",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
            catch (InvalidDataException dataEx)
            {
                lblStatus.Text = "Помилка структури FB2.";
                MessageBox.Show(
                    $"Невідповідність стандарту FB2:\n\n{dataEx.Message}",
                    "Некоректна структура книги",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
            catch (UnauthorizedAccessException authEx)
            {
                lblStatus.Text = "Відмовлено в доступі до файлу або папки.";
                MessageBox.Show(
                    $"Недостатньо прав доступу для читання або запису файлу.\nВиберіть іншу папку (наприклад, Робочий стіл або Документи).\n\nДеталі: {authEx.Message}",
                    "Помилка прав доступу",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
            catch (IOException ioEx)
            {
                lblStatus.Text = "Помилка файлової системи або недостатньо місця на диску.";
                MessageBox.Show(
                    $"Помилка читання/запису диска (перевірте вільне місце та чи не відкритий файл в іншій програмі):\n\n{ioEx.Message}",
                    "Помилка введення-виведення (IO)",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
            catch (Exception ex)
            {
                lblStatus.Text = "Непередбачена помилка.";
                MessageBox.Show(
                    $"Сталася непередбачена помилка:\n\n{ex.Message}",
                    "Помилка",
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
