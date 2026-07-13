using System;
using System.Drawing;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Runtime.InteropServices;
using WindowsInput;
using WindowsInput.Native;

namespace AtlyssLazyFishing
{
    public partial class Form1 : Form
    {
        // --- Элементы интерфейса ---
        private Label labelInfo;
        private Button btnSelectArea;
        private Button btnPickColor;
        private Panel colorPreview;
        private CheckBox chkOverlay;

        // Настройки
        private Label lblPullDelay;
        private NumericUpDown numPullDelay;
        private Label lblCastDelay;
        private NumericUpDown numCastDelay;
        private CheckBox chkAutoCast;

        private Label labelStatus;
        private Button btnStartStop;
        private Button btnLang;
        private TextBox txtLog;

        // --- Переменные бота ---
        private bool isRunning = false;
        private bool isEnglish = false;
        private InputSimulator inputSim = new InputSimulator();
        private Rectangle scanArea = Rectangle.Empty;
        private Color targetColor = Color.Empty;

        private OverlayForm overlayForm;
        private SelectionForm activeSelectionForm = null;

        // --- WinAPI для хоткеев ---
        [DllImport("user32.dll")]
        private static extern bool RegisterHotKey(IntPtr hWnd, int id, int fsModifiers, int vlc);
        [DllImport("user32.dll")]
        private static extern bool UnregisterHotKey(IntPtr hWnd, int id);

        private const int HOTKEY_AREA = 1;
        private const int HOTKEY_COLOR = 2;
        private const int HOTKEY_START = 3;

        public Form1()
        {
            SetupUI();

            RegisterHotKey(this.Handle, HOTKEY_AREA, 0, 0x76);  // F7
            RegisterHotKey(this.Handle, HOTKEY_COLOR, 0, 0x77); // F8
            RegisterHotKey(this.Handle, HOTKEY_START, 0, 0x78); // F9

            overlayForm = new OverlayForm();
            UpdateLanguage();
        }

        private void SetupUI()
        {
            this.Text = "AtlyssLazyFishing V1";
            this.Size = new Size(360, 610);
            this.StartPosition = FormStartPosition.CenterScreen;
            this.FormBorderStyle = FormBorderStyle.FixedSingle;
            this.MaximizeBox = false;
            this.TopMost = true;

            btnLang = new Button();
            btnLang.Text = "RU";
            btnLang.Size = new Size(40, 25);
            btnLang.Location = new Point(290, 10);
            btnLang.Cursor = Cursors.Hand;
            btnLang.Click += (s, e) => ToggleLanguage();
            this.Controls.Add(btnLang);

            labelInfo = new Label();
            labelInfo.Location = new Point(15, 10);
            labelInfo.AutoSize = true;
            this.Controls.Add(labelInfo);

            btnSelectArea = new Button();
            btnSelectArea.Location = new Point(15, 90);
            btnSelectArea.Size = new Size(310, 35);
            btnSelectArea.Click += (s, e) => StartAreaSelection();
            this.Controls.Add(btnSelectArea);

            btnPickColor = new Button();
            btnPickColor.Location = new Point(15, 130);
            btnPickColor.Size = new Size(260, 35);
            btnPickColor.Click += (s, e) => StartColorPicking();
            this.Controls.Add(btnPickColor);

            colorPreview = new Panel();
            colorPreview.Location = new Point(285, 130);
            colorPreview.Size = new Size(40, 35);
            colorPreview.BorderStyle = BorderStyle.FixedSingle;
            colorPreview.BackColor = Color.Gray;
            this.Controls.Add(colorPreview);

            chkOverlay = new CheckBox();
            chkOverlay.Location = new Point(15, 170);
            chkOverlay.AutoSize = true;
            chkOverlay.Checked = true;
            chkOverlay.CheckedChanged += (s, e) => UpdateOverlay();
            this.Controls.Add(chkOverlay);

            // --- БЛОК НАСТРОЕК ---
            Label separator = new Label() { BorderStyle = BorderStyle.Fixed3D, Height = 2, Width = 310, Location = new Point(15, 200) };
            this.Controls.Add(separator);

            lblPullDelay = new Label() { Location = new Point(15, 210), AutoSize = true };
            this.Controls.Add(lblPullDelay);

            numPullDelay = new NumericUpDown() { Location = new Point(225, 208), Width = 100, Minimum = 0, Maximum = 15000, Value = 4000 };
            this.Controls.Add(numPullDelay);

            lblCastDelay = new Label() { Location = new Point(15, 240), AutoSize = true };
            this.Controls.Add(lblCastDelay);

            numCastDelay = new NumericUpDown() { Location = new Point(225, 238), Width = 100, Minimum = 0, Maximum = 15000, Value = 3500 };
            this.Controls.Add(numCastDelay);

            chkAutoCast = new CheckBox() { Location = new Point(15, 270), AutoSize = true, Checked = false };
            this.Controls.Add(chkAutoCast);

            // --- БЛОК СТАРТА И ЛОГОВ ---
            Label separator2 = new Label() { BorderStyle = BorderStyle.Fixed3D, Height = 2, Width = 310, Location = new Point(15, 300) };
            this.Controls.Add(separator2);

            labelStatus = new Label();
            labelStatus.Location = new Point(15, 310);
            labelStatus.Font = new Font("Segoe UI", 12, FontStyle.Bold);
            labelStatus.ForeColor = Color.DarkRed;
            labelStatus.AutoSize = true;
            this.Controls.Add(labelStatus);

            btnStartStop = new Button();
            btnStartStop.Location = new Point(15, 340);
            btnStartStop.Size = new Size(310, 50);
            btnStartStop.Font = new Font("Segoe UI", 11, FontStyle.Bold);
            btnStartStop.Click += (s, e) => ToggleBot();
            this.Controls.Add(btnStartStop);

            txtLog = new TextBox();
            txtLog.Location = new Point(15, 400);
            txtLog.Size = new Size(310, 150);
            txtLog.Multiline = true;
            txtLog.ReadOnly = true;
            txtLog.ScrollBars = ScrollBars.Vertical;
            txtLog.BackColor = Color.White;
            this.Controls.Add(txtLog);
        }

        // --- Логика перевода ---
        private void ToggleLanguage()
        {
            isEnglish = !isEnglish;
            btnLang.Text = isEnglish ? "EN" : "RU";
            UpdateLanguage();
        }

        private void UpdateLanguage()
        {
            if (isEnglish)
            {
                labelInfo.Text = "1. [F7] Select scanning area.\n2. Wait for '!' and press [F8] to pick color.\n3. Adjust delays below (if needed).\n4. Press [F9] to Start / Stop.";
                btnSelectArea.Text = "1. Select Scan Area [F7]";
                btnPickColor.Text = "2. Pick Target Color [F8]";
                chkOverlay.Text = "Show scanning overlay on screen";

                lblPullDelay.Text = "Pull Delay (ms):";
                lblCastDelay.Text = "Cast Delay (ms):";
                chkAutoCast.Text = "Auto-cast rod on Start (presses F)";

                btnStartStop.Text = "3. START / STOP [F9]";
                labelStatus.Text = isRunning ? "Status: RUNNING" : "Status: STOPPED";
            }
            else
            {
                // Аккуратный список в один столбик
                labelInfo.Text = "1. [F7] Выдели зону сканирования.\n2. Дождись '!' и нажми [F8] для пипетки.\n3. Настрой задержки (если нужно).\n4. Нажми [F9] для Старта / Стопа.";
                btnSelectArea.Text = "1. Выделить Зону [F7]";
                btnPickColor.Text = "2. Пипетка цвета [F8]";
                chkOverlay.Text = "Показывать зеленую рамку на экране";

                lblPullDelay.Text = "Задержка вытягивания (мс):";
                lblCastDelay.Text = "Задержка заброса (мс):";
                chkAutoCast.Text = "Авто-заброс при старте (нажмет F)";

                btnStartStop.Text = "3. СТАРТ / СТОП [F9]";
                labelStatus.Text = isRunning ? "Статус: РАБОТАЕТ" : "Статус: ОСТАНОВЛЕН";
            }
        }

        // --- Система Логирования ---
        private void AddLog(string msg)
        {
            if (this.InvokeRequired)
            {
                this.Invoke(new Action<string>(AddLog), msg);
                return;
            }

            if (txtLog.TextLength > 10000) txtLog.Clear();

            string time = DateTime.Now.ToString("HH:mm:ss");
            txtLog.AppendText($"[{time}] {msg}\r\n");
        }

        private int GetPullDelay() => (int)this.Invoke((Func<int>)(() => (int)numPullDelay.Value));
        private int GetCastDelay() => (int)this.Invoke((Func<int>)(() => (int)numCastDelay.Value));
        private bool GetAutoCast() => (bool)this.Invoke((Func<bool>)(() => chkAutoCast.Checked));

        // --- Обработка Хоткеев ---
        protected override void WndProc(ref Message m)
        {
            if (m.Msg == 0x0312)
            {
                int id = m.WParam.ToInt32();
                if (id == HOTKEY_AREA) StartAreaSelection();
                else if (id == HOTKEY_COLOR) StartColorPicking();
                else if (id == HOTKEY_START) ToggleBot();
            }
            base.WndProc(ref m);
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            UnregisterHotKey(this.Handle, HOTKEY_AREA);
            UnregisterHotKey(this.Handle, HOTKEY_COLOR);
            UnregisterHotKey(this.Handle, HOTKEY_START);
            overlayForm?.Dispose();
            activeSelectionForm?.Dispose();
            base.OnFormClosing(e);
        }

        // --- Инструменты ---
        private void StartAreaSelection()
        {
            if (activeSelectionForm != null)
            {
                bool wasSameMode = activeSelectionForm.CurrentMode == SelectionMode.Area;
                activeSelectionForm.DialogResult = DialogResult.Cancel;
                activeSelectionForm.Close();
                activeSelectionForm = null;
                if (wasSameMode) return;
            }

            using (activeSelectionForm = new SelectionForm(SelectionMode.Area))
            {
                if (activeSelectionForm.ShowDialog() == DialogResult.OK)
                {
                    scanArea = activeSelectionForm.SelectedArea;
                    UpdateOverlay();
                    AddLog(isEnglish ? $"Area selected: {scanArea.Width}x{scanArea.Height}" : $"Зона выделена: {scanArea.Width}x{scanArea.Height}");
                }
            }
            activeSelectionForm = null;
        }

        private void StartColorPicking()
        {
            if (activeSelectionForm != null)
            {
                bool wasSameMode = activeSelectionForm.CurrentMode == SelectionMode.Color;
                activeSelectionForm.DialogResult = DialogResult.Cancel;
                activeSelectionForm.Close();
                activeSelectionForm = null;
                if (wasSameMode) return;
            }

            using (activeSelectionForm = new SelectionForm(SelectionMode.Color))
            {
                if (activeSelectionForm.ShowDialog() == DialogResult.OK)
                {
                    targetColor = activeSelectionForm.SelectedColor;
                    colorPreview.BackColor = targetColor;
                    AddLog(isEnglish ? $"Color picked: RGB({targetColor.R}, {targetColor.G}, {targetColor.B})" : $"Цвет выбран: RGB({targetColor.R}, {targetColor.G}, {targetColor.B})");
                }
            }
            activeSelectionForm = null;
        }

        private void UpdateOverlay()
        {
            if (chkOverlay.Checked && scanArea != Rectangle.Empty)
            {
                overlayForm.SetArea(scanArea);
                if (!overlayForm.Visible) overlayForm.Show();
            }
            else
            {
                overlayForm.Hide();
            }
        }

        // --- Логика Бота ---
        private void ToggleBot()
        {
            if (scanArea == Rectangle.Empty || targetColor == Color.Empty || targetColor == Color.Gray)
            {
                string msg = isEnglish ? "Select area (F7) and color (F8) first!" : "Сначала выдели зону (F7) и цвет (F8)!";
                MessageBox.Show(msg, isEnglish ? "Error" : "Ошибка", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            isRunning = !isRunning;

            if (isRunning)
            {
                labelStatus.Text = isEnglish ? "Status: RUNNING" : "Статус: РАБОТАЕТ";
                labelStatus.ForeColor = Color.DarkGreen;
                Task.Run(() => FishingLoop());
            }
            else
            {
                labelStatus.Text = isEnglish ? "Status: STOPPED" : "Статус: ОСТАНОВЛЕН";
                labelStatus.ForeColor = Color.DarkRed;
            }
        }

        private async Task FishingLoop()
        {
            AddLog(isEnglish ? "Bot started. Waiting..." : "Бот запущен. Ожидание...");

            if (GetAutoCast())
            {
                int cDelay = GetCastDelay();
                AddLog(isEnglish ? $"Auto-casting rod... (Wait {cDelay}ms)" : $"Авто-заброс удочки... (Ожидание {cDelay}мс)");
                inputSim.Keyboard.KeyPress(VirtualKeyCode.VK_F);
                await Task.Delay(cDelay);
            }

            while (isRunning)
            {
                bool biteDetected = false;

                using (Bitmap currentImage = CaptureScreen(scanArea))
                {
                    if (SearchForTargetColor(currentImage, targetColor))
                    {
                        biteDetected = true;
                    }
                }

                if (biteDetected)
                {
                    int pDelay = GetPullDelay();
                    int cDelay = GetCastDelay();

                    AddLog(isEnglish ? $"Bite! Pulling fish... (Wait {pDelay}ms)" : $"Поклевка! Вытягиваем... (Ожидание {pDelay}мс)");
                    inputSim.Keyboard.KeyPress(VirtualKeyCode.VK_F);
                    await Task.Delay(pDelay);

                    if (!isRunning) break;

                    AddLog(isEnglish ? $"Casting rod... (Wait {cDelay}ms)" : $"Закидываем удочку... (Ожидание {cDelay}мс)");
                    inputSim.Keyboard.KeyPress(VirtualKeyCode.VK_F);
                    await Task.Delay(cDelay);

                    AddLog(isEnglish ? "Waiting for fish..." : "Ждем рыбу...");
                }

                await Task.Delay(100);
            }
            AddLog(isEnglish ? "Bot stopped." : "Бот остановлен.");
        }

        private Bitmap CaptureScreen(Rectangle rect)
        {
            Bitmap bmp = new Bitmap(rect.Width, rect.Height);
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.CopyFromScreen(rect.Location, Point.Empty, rect.Size);
            }
            return bmp;
        }

        private bool SearchForTargetColor(Bitmap bmp, Color target)
        {
            int tolerance = 20;
            for (int x = 0; x < bmp.Width; x += 2)
            {
                for (int y = 0; y < bmp.Height; y += 2)
                {
                    Color c = bmp.GetPixel(x, y);
                    if (Math.Abs(c.R - target.R) < tolerance &&
                        Math.Abs(c.G - target.G) < tolerance &&
                        Math.Abs(c.B - target.B) < tolerance)
                    {
                        return true;
                    }
                }
            }
            return false;
        }
    }

    // =========================================================================
    // Вспомогательные классы
    // =========================================================================

    public enum SelectionMode { Area, Color }

    public class SelectionForm : Form
    {
        public Rectangle SelectedArea { get; private set; }
        public Color SelectedColor { get; private set; }
        public SelectionMode CurrentMode { get; private set; }

        private Bitmap screenSnapshot;
        private Point startPoint;
        private Rectangle currentRect;
        private bool isDragging = false;

        public SelectionForm(SelectionMode mode)
        {
            this.CurrentMode = mode;
            this.FormBorderStyle = FormBorderStyle.None;
            this.WindowState = FormWindowState.Maximized;
            this.TopMost = true;
            this.Cursor = mode == SelectionMode.Area ? Cursors.Cross : Cursors.UpArrow;
            this.DoubleBuffered = true;

            int w = Screen.PrimaryScreen!.Bounds.Width;
            int h = Screen.PrimaryScreen!.Bounds.Height;
            screenSnapshot = new Bitmap(w, h);
            using (Graphics g = Graphics.FromImage(screenSnapshot))
            {
                g.CopyFromScreen(0, 0, 0, 0, screenSnapshot.Size);
            }
            this.BackgroundImage = screenSnapshot;
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left)
            {
                if (CurrentMode == SelectionMode.Color)
                {
                    SelectedColor = screenSnapshot.GetPixel(e.X, e.Y);
                    this.DialogResult = DialogResult.OK;
                    this.Close();
                }
                else
                {
                    isDragging = true;
                    startPoint = e.Location;
                }
            }
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            if (isDragging && CurrentMode == SelectionMode.Area)
            {
                int x = Math.Min(startPoint.X, e.X);
                int y = Math.Min(startPoint.Y, e.Y);
                int width = Math.Abs(startPoint.X - e.X);
                int height = Math.Abs(startPoint.Y - e.Y);

                currentRect = new Rectangle(x, y, width, height);
                this.Invalidate();
            }
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            if (isDragging && CurrentMode == SelectionMode.Area)
            {
                isDragging = false;
                if (currentRect.Width > 5 && currentRect.Height > 5)
                {
                    SelectedArea = currentRect;
                    this.DialogResult = DialogResult.OK;
                }
                this.Close();
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            if (CurrentMode == SelectionMode.Area && currentRect != Rectangle.Empty)
            {
                using (SolidBrush darkBrush = new SolidBrush(Color.FromArgb(120, 0, 0, 0)))
                {
                    e.Graphics.FillRectangle(darkBrush, this.ClientRectangle);
                }
                e.Graphics.DrawImage(screenSnapshot, currentRect, currentRect, GraphicsUnit.Pixel);
                using (Pen pen = new Pen(Color.Red, 2))
                {
                    e.Graphics.DrawRectangle(pen, currentRect);
                }
            }
        }

        protected override void OnClosed(EventArgs e)
        {
            screenSnapshot?.Dispose();
            base.OnClosed(e);
        }
    }

    public class OverlayForm : Form
    {
        private Rectangle scanArea;

        public OverlayForm()
        {
            this.FormBorderStyle = FormBorderStyle.None;
            this.WindowState = FormWindowState.Maximized;
            this.TopMost = true;
            this.ShowInTaskbar = false;
            this.BackColor = Color.Wheat;
            this.TransparencyKey = Color.Wheat;
        }

        public void SetArea(Rectangle area)
        {
            scanArea = area;
            this.Invalidate();
        }

        protected override CreateParams CreateParams
        {
            get
            {
                CreateParams cp = base.CreateParams;
                cp.ExStyle |= 0x80000;
                cp.ExStyle |= 0x20;
                return cp;
            }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            if (scanArea != Rectangle.Empty)
            {
                using (Pen pen = new Pen(Color.LimeGreen, 3))
                {
                    e.Graphics.DrawRectangle(pen, scanArea);
                }
            }
        }
    }
}
