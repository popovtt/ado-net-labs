using System.Data;
using Microsoft.Data.SqlClient;

namespace PhoneCallsApp;

public class MainForm : Form
{
    private readonly DataGridView _gridSubscribers = MakeGrid();
    private readonly DataGridView _gridCities = MakeGrid();
    private readonly DataGridView _gridCalls = MakeGrid();
    private readonly DataGridView _gridReport = MakeGrid();

    private readonly ComboBox _cbSubscriber = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 320 };
    private readonly ComboBox _cbCity = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 200 };
    private readonly Label _lblTotal = new() { AutoSize = true, Margin = new Padding(20, 6, 3, 3), Font = new Font("Segoe UI", 10, FontStyle.Bold) };
    private readonly ToolStripStatusLabel _status = new();

    private bool _loading;

    public MainForm()
    {
        Text = "Телефонні розмови — ADO.NET";
        Font = new Font("Segoe UI", 10);
        Size = new Size(1150, 680);
        StartPosition = FormStartPosition.CenterScreen;

        // --- Вкладки ---
        var tabs = new TabControl { Dock = DockStyle.Fill };
        tabs.TabPages.Add(MakePage("Абоненти", _gridSubscribers));
        tabs.TabPages.Add(MakePage("Міста й тарифи", _gridCities));
        tabs.TabPages.Add(MakeCallsPage());
        tabs.TabPages.Add(MakePage("Підсумки по абонентах", _gridReport));

        // --- Панель інструментів ---
        var toolbar = new ToolStrip { GripStyle = ToolStripGripStyle.Hidden };
        toolbar.Items.Add(new ToolStripButton("Оновити", null, (_, _) => SafeRun(LoadAll)));
        toolbar.Items.Add(new ToolStripSeparator());
        toolbar.Items.Add(new ToolStripButton("Перестворити БД зі скрипту", null, (_, _) => RecreateDatabase()));

        var statusStrip = new StatusStrip();
        statusStrip.Items.Add(_status);

        // Fill-елемент додається першим, щоб докування працювало коректно
        Controls.Add(tabs);
        Controls.Add(toolbar);
        Controls.Add(statusStrip);

        _cbSubscriber.SelectedIndexChanged += (_, _) => { if (!_loading) SafeRun(LoadCalls); };
        _cbCity.SelectedIndexChanged += (_, _) => { if (!_loading) SafeRun(LoadCalls); };
        _gridReport.CellFormatting += HighlightReportRow;

        Load += (_, _) => SafeRun(() =>
        {
            if (!Db.Exists())
                Db.Recreate();
            LoadAll();
        });
    }

    // ===================== Завантаження даних =====================

    private void LoadAll()
    {
        _gridSubscribers.DataSource = Db.Query("""
            SELECT  SubscriberId AS [№],
                    LastName     AS [Прізвище],
                    FirstName    AS [Ім'я],
                    MiddleName   AS [По батькові],
                    PhoneNumber  AS [Телефон],
                    Street + N', буд. ' + House + ISNULL(N', кв. ' + Apartment, N'') AS [Домашня адреса]
            FROM    Subscribers
            ORDER BY LastName, FirstName
            """);

        _gridCities.DataSource = Db.Query("""
            SELECT  CityId          AS [№],
                    CityName        AS [Місто],
                    PhoneCode       AS [Телефонний код],
                    TariffPerMinute AS [Тариф, грн/хв]
            FROM    Cities
            ORDER BY CityName
            """);

        _loading = true;
        try
        {
            BindCombo(_cbSubscriber, Db.Query("""
                SELECT Id, Name FROM (
                    SELECT 0 AS Id, N'— усі абоненти —' AS Name, 0 AS Ord
                    UNION ALL
                    SELECT SubscriberId, LastName + N' ' + FirstName + N' (' + PhoneNumber + N')', 1
                    FROM Subscribers
                ) t
                ORDER BY Ord, Name
                """));

            BindCombo(_cbCity, Db.Query("""
                SELECT Id, Name FROM (
                    SELECT 0 AS Id, N'— усі міста —' AS Name, 0 AS Ord
                    UNION ALL
                    SELECT CityId, CityName + N' (' + PhoneCode + N')', 1
                    FROM Cities
                ) t
                ORDER BY Ord, Name
                """));
        }
        finally
        {
            _loading = false;
        }

        LoadCalls();
        LoadReport();
        _status.Text = $"Підключено до (localdb)\\MSSQLLocalDB, база PhoneCalls. Оновлено {DateTime.Now:HH:mm:ss}";
    }

    private void LoadCalls()
    {
        var subscriberId = Convert.ToInt32(_cbSubscriber.SelectedValue ?? 0);
        var cityId = Convert.ToInt32(_cbCity.SelectedValue ?? 0);

        var table = Db.Query("""
            SELECT  CallDate        AS [Дата],
                    Subscriber      AS [Абонент],
                    PhoneNumber     AS [Телефон абонента],
                    CityName        AS [Місто],
                    PhoneCode       AS [Код міста],
                    DurationMin     AS [Тривалість, хв],
                    TariffPerMinute AS [Тариф, грн/хв],
                    Cost            AS [Вартість, грн]
            FROM    vCallDetails
            WHERE   (@sid = 0 OR SubscriberId = @sid)
              AND   (@cid = 0 OR CityId = @cid)
            ORDER BY CallDate
            """,
            new SqlParameter("@sid", SqlDbType.Int) { Value = subscriberId },
            new SqlParameter("@cid", SqlDbType.Int) { Value = cityId });

        _gridCalls.DataSource = table;

        decimal totalCost = 0;
        int totalMin = 0;
        foreach (DataRow row in table.Rows)
        {
            totalCost += (decimal)row["Вартість, грн"];
            totalMin += (int)row["Тривалість, хв"];
        }
        _lblTotal.Text = $"Розмов: {table.Rows.Count}   Хвилин: {totalMin}   Сума: {totalCost:N2} грн";
    }

    private void LoadReport()
    {
        _gridReport.DataSource = Db.Query("""
            SELECT  s.LastName + N' ' + s.FirstName + ISNULL(N' ' + s.MiddleName, N'') AS [Абонент],
                    s.PhoneNumber                                    AS [Телефон],
                    COUNT(c.CallId)                                  AS [Кількість розмов],
                    COUNT(DISTINCT c.CityId)                         AS [Різних міст],
                    ISNULL(SUM(c.DurationMin), 0)                    AS [Хвилин],
                    CAST(ISNULL(SUM(c.DurationMin * ci.TariffPerMinute), 0) AS DECIMAL(10,2)) AS [Сума, грн]
            FROM    Subscribers s
            LEFT JOIN Calls  c  ON c.SubscriberId = s.SubscriberId
            LEFT JOIN Cities ci ON ci.CityId      = c.CityId
            GROUP BY s.SubscriberId, s.LastName, s.FirstName, s.MiddleName, s.PhoneNumber
            ORDER BY [Сума, грн] DESC
            """);
    }

    private void RecreateDatabase()
    {
        var answer = MessageBox.Show(
            "Базу PhoneCalls буде видалено і створено заново з файлу Database\\PhoneCalls.sql. Продовжити?",
            "Перестворення БД", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
        if (answer != DialogResult.Yes) return;

        SafeRun(() =>
        {
            Db.Recreate();
            LoadAll();
        });
    }

    // ===================== Допоміжне =====================

    private void SafeRun(Action action)
    {
        try
        {
            Cursor = Cursors.WaitCursor;
            action();
        }
        catch (Exception ex)
        {
            _status.Text = "Помилка: " + ex.Message;
            MessageBox.Show(ex.Message, "Помилка роботи з БД", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        finally
        {
            Cursor = Cursors.Default;
        }
    }

    private static void BindCombo(ComboBox combo, DataTable data)
    {
        var previous = combo.SelectedValue;
        combo.DisplayMember = "Name";
        combo.ValueMember = "Id";
        combo.DataSource = data;
        if (previous != null) combo.SelectedValue = previous;
        if (combo.SelectedIndex < 0 && combo.Items.Count > 0) combo.SelectedIndex = 0;
    }

    /// <summary>Підсвічує абонентів, які дзвонили щонайменше у два різні міста.</summary>
    private void HighlightReportRow(object? sender, DataGridViewCellFormattingEventArgs e)
    {
        if (e.RowIndex < 0 || e.CellStyle is null) return;
        var value = _gridReport.Rows[e.RowIndex].Cells["Різних міст"].Value;
        if (value is int cities && cities >= 2)
            e.CellStyle.BackColor = Color.FromArgb(226, 239, 218);
    }

    private TabPage MakeCallsPage()
    {
        var page = new TabPage("Телефонні розмови");

        var filters = new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true, Padding = new Padding(4), WrapContents = true };
        filters.Controls.Add(new Label { Text = "Абонент:", AutoSize = true, Margin = new Padding(3, 6, 3, 3) });
        filters.Controls.Add(_cbSubscriber);
        filters.Controls.Add(new Label { Text = "Місто:", AutoSize = true, Margin = new Padding(12, 6, 3, 3) });
        filters.Controls.Add(_cbCity);
        filters.Controls.Add(_lblTotal);

        page.Controls.Add(_gridCalls);
        page.Controls.Add(filters);
        return page;
    }

    private static TabPage MakePage(string title, Control content)
    {
        var page = new TabPage(title);
        page.Controls.Add(content);
        return page;
    }

    private static DataGridView MakeGrid()
    {
        var grid = new DataGridView
        {
            Dock = DockStyle.Fill,
            ReadOnly = true,
            AllowUserToAddRows = false,
            AllowUserToDeleteRows = false,
            AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
            SelectionMode = DataGridViewSelectionMode.FullRowSelect,
            RowHeadersVisible = false,
            BackgroundColor = SystemColors.Window,
        };

        // Формати чисел і дат для автоматично згенерованих колонок
        grid.DataBindingComplete += (_, _) =>
        {
            foreach (DataGridViewColumn col in grid.Columns)
            {
                if (col.ValueType == typeof(decimal))
                {
                    col.DefaultCellStyle.Format = "N2";
                    col.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
                }
                else if (col.ValueType == typeof(DateTime))
                {
                    col.DefaultCellStyle.Format = "dd.MM.yyyy HH:mm";
                }
                else if (col.ValueType == typeof(int))
                {
                    col.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
                }
            }
        };
        return grid;
    }
}
