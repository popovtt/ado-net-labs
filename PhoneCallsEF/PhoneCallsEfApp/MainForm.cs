using Microsoft.EntityFrameworkCore;
using PhoneCallsEfApp.Data;
using PhoneCallsEfApp.Models;

namespace PhoneCallsEfApp;

public class MainForm : Form
{
    private readonly DataGridView _gridSubscribers = MakeGrid();
    private readonly DataGridView _gridCities = MakeGrid();
    private readonly DataGridView _gridCalls = MakeGrid();
    private readonly DataGridView _gridReport = MakeGrid();
    private readonly TextBox _sqlLog = new()
    {
        Dock = DockStyle.Fill, Multiline = true, ReadOnly = true, ScrollBars = ScrollBars.Both,
        WordWrap = false, Font = new Font("Consolas", 9.5f), BackColor = SystemColors.Window,
    };

    private readonly ComboBox _cbSubscriber = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 320 };
    private readonly ComboBox _cbCity = new() { DropDownStyle = ComboBoxStyle.DropDownList, Width = 200 };
    private readonly Label _lblTotal = new() { AutoSize = true, Margin = new Padding(20, 6, 3, 3), Font = new Font("Segoe UI", 10, FontStyle.Bold) };
    private readonly ToolStripStatusLabel _status = new();

    private bool _loading;

    public MainForm()
    {
        Text = "Телефонні розмови — Entity Framework Core";
        Font = new Font("Segoe UI", 10);
        Size = new Size(1150, 680);
        StartPosition = FormStartPosition.CenterScreen;

        var tabs = new TabControl { Dock = DockStyle.Fill };
        tabs.TabPages.Add(MakePage("Абоненти", _gridSubscribers));
        tabs.TabPages.Add(MakePage("Міста й тарифи", _gridCities));
        tabs.TabPages.Add(MakeCallsPage());
        tabs.TabPages.Add(MakePage("Підсумки по абонентах", _gridReport));
        tabs.TabPages.Add(MakePage("SQL-лог EF Core", _sqlLog));

        var toolbar = new ToolStrip { GripStyle = ToolStripGripStyle.Hidden };
        toolbar.Items.Add(new ToolStripButton("Оновити", null, (_, _) => SafeRun(LoadAll)));
        toolbar.Items.Add(new ToolStripSeparator());
        toolbar.Items.Add(new ToolStripButton("Перестворити БД", null, (_, _) => RecreateDatabase()));
        toolbar.Items.Add(new ToolStripSeparator());
        toolbar.Items.Add(new ToolStripButton("Очистити SQL-лог", null, (_, _) => _sqlLog.Clear()));

        var statusStrip = new StatusStrip();
        statusStrip.Items.Add(_status);

        Controls.Add(tabs);
        Controls.Add(toolbar);
        Controls.Add(statusStrip);

        PhoneCallsContext.SqlLog = msg => _sqlLog.AppendText(msg.ReplaceLineEndings(Environment.NewLine) + Environment.NewLine);

        _cbSubscriber.SelectedIndexChanged += (_, _) => { if (!_loading) SafeRun(LoadCalls); };
        _cbCity.SelectedIndexChanged += (_, _) => { if (!_loading) SafeRun(LoadCalls); };
        _gridReport.CellFormatting += HighlightReportRow;

        Load += (_, _) => SafeRun(() =>
        {
            using (var db = new PhoneCallsContext())
                db.Database.EnsureCreated();   // створює БД із початковими даними, якщо її ще немає
            LoadAll();
        });
    }

    // ===================== Запити LINQ to Entities =====================

    private void LoadAll()
    {
        using var db = new PhoneCallsContext();

        _gridSubscribers.DataSource = db.Subscribers
            .AsNoTracking()
            .OrderBy(s => s.LastName).ThenBy(s => s.FirstName)
            .Select(s => new SubscriberRow(
                s.SubscriberId, s.LastName, s.FirstName, s.MiddleName, s.PhoneNumber,
                s.Street + ", буд. " + s.House + (s.Apartment != null ? ", кв. " + s.Apartment : "")))
            .ToList();

        _gridCities.DataSource = db.Cities
            .AsNoTracking()
            .OrderBy(c => c.CityName)
            .Select(c => new CityRow(c.CityId, c.CityName, c.PhoneCode, c.TariffPerMinute))
            .ToList();

        _loading = true;
        try
        {
            var subscribers = db.Subscribers.AsNoTracking()
                .OrderBy(s => s.LastName).ThenBy(s => s.FirstName)
                .Select(s => new ComboItem(s.SubscriberId, s.LastName + " " + s.FirstName + " (" + s.PhoneNumber + ")"))
                .ToList();
            subscribers.Insert(0, new ComboItem(0, "— усі абоненти —"));
            BindCombo(_cbSubscriber, subscribers);

            var cities = db.Cities.AsNoTracking()
                .OrderBy(c => c.CityName)
                .Select(c => new ComboItem(c.CityId, c.CityName + " (" + c.PhoneCode + ")"))
                .ToList();
            cities.Insert(0, new ComboItem(0, "— усі міста —"));
            BindCombo(_cbCity, cities);
        }
        finally
        {
            _loading = false;
        }

        LoadCalls();
        LoadReport();
        _status.Text = $"EF Core → (localdb)\\MSSQLLocalDB, база PhoneCallsEF. Оновлено {DateTime.Now:HH:mm:ss}";
    }

    private void LoadCalls()
    {
        var subscriberId = (_cbSubscriber.SelectedItem as ComboItem)?.Id ?? 0;
        var cityId = (_cbCity.SelectedItem as ComboItem)?.Id ?? 0;

        using var db = new PhoneCallsContext();

        // Запит будується поступово: фільтри додаються лише якщо їх обрано
        IQueryable<Call> query = db.Calls.AsNoTracking();
        if (subscriberId != 0) query = query.Where(c => c.SubscriberId == subscriberId);
        if (cityId != 0) query = query.Where(c => c.CityId == cityId);

        // Навігаційні властивості (c.Subscriber, c.City) EF перетворює на JOIN
        var rows = query
            .OrderBy(c => c.CallDate)
            .Select(c => new CallRow(
                c.CallDate,
                c.Subscriber.LastName + " " + c.Subscriber.FirstName + " " + (c.Subscriber.MiddleName ?? ""),
                c.Subscriber.PhoneNumber,
                c.City.CityName,
                c.City.PhoneCode,
                c.DurationMin,
                c.City.TariffPerMinute,
                c.DurationMin * c.City.TariffPerMinute))
            .ToList();

        _gridCalls.DataSource = rows;
        _lblTotal.Text = $"Розмов: {rows.Count}   Хвилин: {rows.Sum(r => r.Minutes)}   Сума: {rows.Sum(r => r.Cost):N2} грн";
    }

    private void LoadReport()
    {
        using var db = new PhoneCallsContext();

        _gridReport.DataSource = db.Subscribers
            .AsNoTracking()
            .Select(s => new ReportRow(
                s.LastName + " " + s.FirstName + " " + (s.MiddleName ?? ""),
                s.PhoneNumber,
                s.Calls.Count(),
                s.Calls.Select(c => c.CityId).Distinct().Count(),
                s.Calls.Sum(c => c.DurationMin),
                s.Calls.Sum(c => c.DurationMin * c.City.TariffPerMinute)))
            .ToList()
            .OrderByDescending(r => r.Total)
            .ToList();
    }

    private void RecreateDatabase()
    {
        var answer = MessageBox.Show(
            "Базу PhoneCallsEF буде видалено і створено заново з початковими даними. Продовжити?",
            "Перестворення БД", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
        if (answer != DialogResult.Yes) return;

        SafeRun(() =>
        {
            using (var db = new PhoneCallsContext())
            {
                db.Database.EnsureDeleted();
                db.Database.EnsureCreated();
            }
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
            var message = ex.InnerException?.Message ?? ex.Message;
            _status.Text = "Помилка: " + message;
            MessageBox.Show(message, "Помилка роботи з БД", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        finally
        {
            Cursor = Cursors.Default;
        }
    }

    private static void BindCombo(ComboBox combo, List<ComboItem> items)
    {
        var previousId = (combo.SelectedItem as ComboItem)?.Id;
        combo.DisplayMember = nameof(ComboItem.Name);
        combo.ValueMember = nameof(ComboItem.Id);
        combo.DataSource = items;
        var index = items.FindIndex(i => i.Id == previousId);
        combo.SelectedIndex = index >= 0 ? index : 0;
    }

    /// <summary>Підсвічує абонентів, які дзвонили щонайменше у два різні міста.</summary>
    private void HighlightReportRow(object? sender, DataGridViewCellFormattingEventArgs e)
    {
        if (e.RowIndex < 0 || e.CellStyle is null) return;
        if (_gridReport.Rows[e.RowIndex].DataBoundItem is ReportRow { Cities: >= 2 })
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
