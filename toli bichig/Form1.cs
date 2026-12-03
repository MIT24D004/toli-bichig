#nullable disable
using Microsoft.Data.Sqlite;

namespace toli_bichig
{
    public partial class Form1 : Form
    {
        private readonly string connStr;

        private TextBox txtSearch, txtEn, txtMn, txtRu;
        private ComboBox cmbLang;
        private DataGridView dgvWords, dgvSaved;
        private Button btnAdd, btnEdit, btnDelete, btnClear, btnSave;
        private Button btnAbout;
        private Label lblStatus;

        public Form1()
        {
            InitializeComponent();
            string folder = Path.Combine(
    Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
    "TolBichig");
            Directory.CreateDirectory(folder);
            string dbPath = Path.Combine(folder, "words.db");
            connStr = $"Data Source={dbPath}";
            BuildUI();
            InitDb();
            LoadWords();
            LoadSaved();
        }

        // Designer-т Load event холбогдсон байж болзошгүй тул хоосон үлдээнэ
        private void Form1_Load(object sender, EventArgs e) { }

        // ===== Дизайныг кодоор үүсгэх =====
        private void BuildUI()
        {
            Text = "Толь бичиг";
            ClientSize = new Size(960, 560);
            StartPosition = FormStartPosition.CenterScreen;

            txtSearch = new TextBox { Left = 10, Top = 10, Width = 300, PlaceholderText = "Хайх үг..." };
            cmbLang = new ComboBox { Left = 320, Top = 10, Width = 120, DropDownStyle = ComboBoxStyle.DropDownList };
            cmbLang.Items.AddRange(new object[] { "Бүгд", "Англи", "Монгол", "Орос" });
            cmbLang.SelectedIndex = 0;

            dgvWords = NewGrid(10, 45, 620, 380);
            dgvWords.Columns.Add("colNo", "№");
            dgvWords.Columns.Add("colEn", "Англи");
            dgvWords.Columns.Add("colMn", "Монгол");
            dgvWords.Columns.Add("colRu", "Орос");
            dgvWords.Columns[0].FillWeight = 20;

            dgvSaved = NewGrid(640, 45, 310, 380);
            dgvSaved.Columns.Add("colSaved", "Санасан үг");

            Controls.AddRange(new Control[] { txtSearch, cmbLang, dgvWords, dgvSaved });

            AddLabel("Англи:", 10, 440);
            AddLabel("Монгол:", 220, 440);
            AddLabel("Орос:", 430, 440);
            txtEn = new TextBox { Left = 10, Top = 460, Width = 200 };
            txtMn = new TextBox { Left = 220, Top = 460, Width = 200 };
            txtRu = new TextBox { Left = 430, Top = 460, Width = 200 };

            btnAdd = NewButton("Нэмэх", 10);
            btnEdit = NewButton("Засах", 100);
            btnDelete = NewButton("Устгах", 190);
            btnClear = NewButton("Цэвэрлэх", 280);
            btnSave = NewButton("Санах", 370);
            btnSave.Left = 640; btnSave.Top = 435; btnSave.Width = 130;

            lblStatus = new Label { Left = 10, Top = 535, Width = 600 };

            btnAbout = new Button { Text = "Тухай", Left = 780, Top = 435, Width = 130 };

            Controls.AddRange(new Control[] { txtEn, txtMn, txtRu, btnAdd, btnEdit, btnDelete, btnClear, btnSave, btnAbout, lblStatus });

            txtSearch.TextChanged += (s, e) => LoadWords();
            cmbLang.SelectedIndexChanged += (s, e) => LoadWords();
            dgvWords.SelectionChanged += dgvWords_SelectionChanged;
            btnAdd.Click += btnAdd_Click;
            btnEdit.Click += btnEdit_Click;
            btnDelete.Click += btnDelete_Click;
            btnClear.Click += (s, e) => ClearInputs();
            btnSave.Click += btnSave_Click;
            btnAbout.Click += btnAbout_Click;
        }

        private DataGridView NewGrid(int x, int y, int w, int h)
        {
            return new DataGridView
            {
                Left = x,
                Top = y,
                Width = w,
                Height = h,
                AllowUserToAddRows = false,
                ReadOnly = true,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                MultiSelect = false,
                RowHeadersVisible = false,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill
            };
        }

        private Button NewButton(string text, int x)
        {
            return new Button { Text = text, Left = x, Top = 495, Width = 80, Height = 30 };
        }

        private void AddLabel(string text, int x, int y)
        {
            Controls.Add(new Label { Text = text, Left = x, Top = y, AutoSize = true });
        }

        // ===== Өгөгдлийн сан =====
        private void InitDb()
        {
            using var c = new SqliteConnection(connStr);
            c.Open();
            var cmd = c.CreateCommand();
            cmd.CommandText = @"
                CREATE TABLE IF NOT EXISTS Words(
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    En TEXT, Mn TEXT, Ru TEXT);
                CREATE TABLE IF NOT EXISTS Saved(
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    Word TEXT);";
            cmd.ExecuteNonQuery();

            cmd.CommandText = "SELECT COUNT(*) FROM Words";
            if ((long)cmd.ExecuteScalar() == 0)
            {
                cmd.CommandText = @"
                    INSERT INTO Words(En,Mn,Ru) VALUES
                    ('hello','сайн уу','привет'),
                    ('water','ус','вода'),
                    ('book','ном','книга'),
                    ('house','байшин','дом'),
                    ('friend','найз','друг');";
                cmd.ExecuteNonQuery();
            }
        }

        private int SelectedId()
        {
            if (dgvWords.CurrentRow == null) return -1;
            return dgvWords.CurrentRow.Tag is int id ? id : -1;
        }

        private void LoadWords()
        {
            if (cmbLang == null || dgvWords == null) return;
            string q = txtSearch.Text.Trim();
            int lang = cmbLang.SelectedIndex;

            using var c = new SqliteConnection(connStr);
            c.Open();
            var cmd = c.CreateCommand();
            string where = "";
            if (q != "")
            {
                where = lang switch
                {
                    1 => "WHERE En LIKE @q",
                    2 => "WHERE Mn LIKE @q",
                    3 => "WHERE Ru LIKE @q",
                    _ => "WHERE En LIKE @q OR Mn LIKE @q OR Ru LIKE @q"
                };
                cmd.Parameters.AddWithValue("@q", "%" + q + "%");
            }
            cmd.CommandText = "SELECT Id,En,Mn,Ru FROM Words " + where + " ORDER BY En";

            dgvWords.Rows.Clear();
            int no = 1;
            using var r = cmd.ExecuteReader();
            while (r.Read())
            {
                int idx = dgvWords.Rows.Add(no++, r.GetString(1), r.GetString(2), r.GetString(3));
                dgvWords.Rows[idx].Tag = r.GetInt32(0);
            }
            UpdateStatus();
        }

        private void LoadSaved()
        {
            dgvSaved.Rows.Clear();
            using var c = new SqliteConnection(connStr);
            c.Open();
            var cmd = c.CreateCommand();
            cmd.CommandText = "SELECT Word FROM Saved ORDER BY Id";
            using var r = cmd.ExecuteReader();
            while (r.Read()) dgvSaved.Rows.Add(r.GetString(0));
            UpdateStatus();
        }

        private void UpdateStatus()
        {
            if (lblStatus == null) return;
            using var c = new SqliteConnection(connStr);
            c.Open();
            var cmd = c.CreateCommand();
            cmd.CommandText = "SELECT (SELECT COUNT(*) FROM Words),(SELECT COUNT(*) FROM Saved)";
            using var r = cmd.ExecuteReader();
            if (r.Read()) lblStatus.Text = $"Нийт: {r.GetInt32(0)} үг · Санасан: {r.GetInt32(1)}";
        }

        // ===== Товчнууд =====
        private void dgvWords_SelectionChanged(object sender, EventArgs e)
        {
            var row = dgvWords.CurrentRow;
            if (row == null || row.Cells[1].Value == null) return;
            txtEn.Text = row.Cells[1].Value.ToString();
            txtMn.Text = row.Cells[2].Value.ToString();
            txtRu.Text = row.Cells[3].Value.ToString();
        }

        private bool InputsValid()
        {
            if (string.IsNullOrWhiteSpace(txtEn.Text) &&
                string.IsNullOrWhiteSpace(txtMn.Text) &&
                string.IsNullOrWhiteSpace(txtRu.Text))
            {
                MessageBox.Show("Дор хаяж нэг хэл дээр үг оруулна уу.", "Анхааруулга",
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return false;
            }
            return true;
        }

        private void ClearInputs()
        {
            txtEn.Clear(); txtMn.Clear(); txtRu.Clear();
        }

        private void btnAdd_Click(object sender, EventArgs e)
        {
            if (!InputsValid()) return;
            using var c = new SqliteConnection(connStr);
            c.Open();
            var cmd = c.CreateCommand();
            cmd.CommandText = "INSERT INTO Words(En,Mn,Ru) VALUES(@en,@mn,@ru)";
            cmd.Parameters.AddWithValue("@en", txtEn.Text.Trim());
            cmd.Parameters.AddWithValue("@mn", txtMn.Text.Trim());
            cmd.Parameters.AddWithValue("@ru", txtRu.Text.Trim());
            cmd.ExecuteNonQuery();
            ClearInputs();
            LoadWords();
        }

        private void btnEdit_Click(object sender, EventArgs e)
        {
            int id = SelectedId();
            if (id < 0) { MessageBox.Show("Эхлээд хүснэгтээс мөр сонгоно уу."); return; }
            if (!InputsValid()) return;
            using var c = new SqliteConnection(connStr);
            c.Open();
            var cmd = c.CreateCommand();
            cmd.CommandText = "UPDATE Words SET En=@en,Mn=@mn,Ru=@ru WHERE Id=@id";
            cmd.Parameters.AddWithValue("@en", txtEn.Text.Trim());
            cmd.Parameters.AddWithValue("@mn", txtMn.Text.Trim());
            cmd.Parameters.AddWithValue("@ru", txtRu.Text.Trim());
            cmd.Parameters.AddWithValue("@id", id);
            cmd.ExecuteNonQuery();
            LoadWords();
        }

        private void btnDelete_Click(object sender, EventArgs e)
        {
            int id = SelectedId();
            if (id < 0) { MessageBox.Show("Устгах мөрөө сонгоно уу."); return; }
            if (MessageBox.Show("Сонгосон үгийг устгах уу?", "Баталгаажуулалт",
                MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
            using var c = new SqliteConnection(connStr);
            c.Open();
            var cmd = c.CreateCommand();
            cmd.CommandText = "DELETE FROM Words WHERE Id=@id";
            cmd.Parameters.AddWithValue("@id", id);
            cmd.ExecuteNonQuery();
            ClearInputs();
            LoadWords();
        }

        private void btnSave_Click(object sender, EventArgs e)
        {
            var row = dgvWords.CurrentRow;
            if (row == null || row.Cells[1].Value == null)
            {
                MessageBox.Show("Санах үгээ хүснэгтээс сонгоно уу.");
                return;
            }
            string text = $"{row.Cells[1].Value} - {row.Cells[2].Value} - {row.Cells[3].Value}";
            using var c = new SqliteConnection(connStr);
            c.Open();
            var cmd = c.CreateCommand();
            cmd.CommandText = "INSERT INTO Saved(Word) VALUES(@w)";
            cmd.Parameters.AddWithValue("@w", text);
            cmd.ExecuteNonQuery();
            LoadSaved();
        }

        private void btnAbout_Click(object sender, EventArgs e)
        {
            MessageBox.Show(
                "Оюутны нэр: Мөнгөнцоож\n" +
                "Оюутны код: M.IT24D004\n" +
                "Хичээл: Толь бичиг програм",
                "Тухай",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);
        }
    }
}