using EduManager.Business;

namespace EduManager.UI;

internal partial class EditDialog : Form
{
    private readonly Dictionary<string, Control> inputs = [];
    private bool saving;
    private bool dirty;
    private bool ready;
    private Control? previousHalf;
    private readonly Label caption = Ui.Label("", 12, true);
    private readonly Label validation = Ui.Label("", 9, true);
    public void Changed() { if (ready && !saving) dirty = true; }
    public void AcceptChanges() => dirty = false;
    public void Section(string key)
    {
        var label = Ui.Label(Ui.T(key), Design.Section, true);
        label.ForeColor = Ui.Accent;
        Add("", label, false);
    }
    public DateOnly? OptionalDay(string key) => ((DateTimePicker)inputs[key]).Checked ? Day(key) : null;
    public void OnDateChanged(string key, Action action) => ((DateTimePicker)inputs[key]).ValueChanged += (_, _) => action();
    public Func<Task>? Submit { get; set; }

    public EditDialog() : this("Edit") { }

    public EditDialog(string title)
    {
        InitializeComponent();
        Text = Ui.T(title);
        Font = Ui.Font();
        BackColor = Ui.Surface;
        caption.Dock = DockStyle.Top;
        caption.AutoSize = false;
        caption.Height = 46;
        caption.Padding = new Padding(18, 0, 0, 0);
        caption.TextAlign = ContentAlignment.MiddleLeft;
        caption.Text = Text;
        TextChanged += (_, _) => caption.Text = Text;
        Controls.Add(caption);
        footer.BackColor = Ui.Background;
        ((ActionButton)save).Symbol = Design.Symbol("Save");
        save.Font = cancel.Font = new Font("Segoe UI Semibold", 9.5f);
        save.AutoSize = cancel.AutoSize = true;
        save.MinimumSize = cancel.MinimumSize = new Size(96, 34);
        save.FlatStyle = cancel.FlatStyle = FlatStyle.Flat;
        save.Text = Ui.T("Save");
        cancel.Text = Ui.T("Cancel");
        cancel.DialogResult = DialogResult.Cancel;
        Ui.PaintButton(save, true);
        Ui.PaintButton(cancel, false);
        AcceptButton = save;
        CancelButton = cancel;
        save.Click += async (_, _) => await FinishAsync();
        validation.MaximumSize = new Size(500, 0);
        validation.ForeColor = Design.Danger;
        validation.BackColor = Design.Mix(Ui.Surface, Design.Danger, .10f);
        validation.Padding = new Padding(10, 8, 10, 8);
        validation.AccessibleRole = AccessibleRole.Alert;
        validation.Visible = false;
        scroller.Controls.Add(validation);
        validation.Dock = DockStyle.Top;
        Shown += (_, _) =>
        {
            Design.ApplyFrame(this);
            NativeTheme.Apply(this);
            var area = Screen.FromControl(this).WorkingArea;
            Width = Math.Min(Width, area.Width - 16);
            var preferred = fields.PreferredSize.Height + caption.Height + footer.Height + (Height - ClientSize.Height) + 46;
            Height = Math.Min(Math.Min(Height, Math.Max(MinimumSize.Height, preferred)), area.Height - 16);
            if (Owner is { } parent) Location = new Point(parent.Left + (parent.Width - Width) / 2, parent.Top + (parent.Height - Height) / 2);
            Left = Math.Clamp(Left, area.Left, Math.Max(area.Left, area.Right - Width));
            Top = Math.Clamp(Top, area.Top, Math.Max(area.Top, area.Bottom - Height));
            ready = true;
        };
        FormClosing += (_, args) =>
        {
            args.Cancel = saving || (dirty && DialogResult != DialogResult.OK && !Ui.Confirm(this, "Discard"));
            if (args.Cancel) DialogResult = DialogResult.None;
        };
    }

    public void AddText(string key, string value, bool secret = false, int lines = 1)
    {
        var text = new TextBox { Text = value, UseSystemPasswordChar = secret, Multiline = lines > 1,
            BorderStyle = BorderStyle.FixedSingle, ForeColor = Ui.TextColor, BackColor = Ui.Background, MaxLength = secret ? 150 : 3000 };
        if (lines > 1) { text.Height = lines * 23; text.ScrollBars = ScrollBars.Vertical; }
        Add(key, text);
    }

    public void Number(string key, int value, int min, int max) =>
        Add(key, new SchoolNumber { Minimum = min, Maximum = max, Value = Math.Clamp(value, min, max),
            BackColor = Ui.Surface, BorderStyle = BorderStyle.FixedSingle, ForeColor = Ui.TextColor });

    public void Date(string key, DateOnly value, bool time = false, bool optional = false)
    {
        var date = new SchoolDatePicker { Format = DateTimePickerFormat.Custom, CustomFormat = time ? "HH:mm" : "dd.MM.yyyy",
            ShowUpDown = time, ShowCheckBox = optional, Checked = !optional };
        if (value != default) { date.Value = value.ToDateTime(TimeOnly.MinValue); date.Checked = true; }
        Add(key, date);
    }

    public void Time(string key, int minute)
    {
        Date(key, DateOnly.FromDateTime(DateTime.Today), time: true);
        ((DateTimePicker)inputs[key]).Value = DateTime.Today.AddMinutes(minute);
    }

    public void Check(string key, bool value)
    {
        var check = new CheckBox { Text = Ui.T(key), Checked = value, AutoSize = true, ForeColor = Ui.TextColor };
        Add(key, check, label: false);
    }

    public void Options(string key, IEnumerable<Choice> choices, int? selected, bool optional = false)
    {
        var combo = new SchoolCombo { DropDownStyle = ComboBoxStyle.DropDownList,
            DisplayMember = nameof(Choice.Label), BackColor = Ui.Background, ForeColor = Ui.TextColor };
        Add(key, combo);
        SetOptions(key, choices, selected, optional);
    }

    public void SetOptions(string key, IEnumerable<Choice> choices, int? selected, bool optional = false)
    {
        var combo = (ComboBox)inputs[key];
        combo.BeginUpdate();
        combo.Items.Clear();
        if (optional) combo.Items.Add(new Choice(0, Ui.T("None")));
        foreach (var choice in choices) combo.Items.Add(choice);
        combo.SelectedItem = combo.Items.Cast<Choice>().FirstOrDefault(x => x.Id == selected);
        if (combo.SelectedIndex < 0 && combo.Items.Count > 0) combo.SelectedIndex = 0;
        combo.EndUpdate();
    }

    public void Enumeration<T>(string key, T value) where T : struct, Enum =>
        Options(key, Enum.GetValues<T>().Select(v => new Choice(Convert.ToInt32(v), Ui.T(v.ToString()))), Convert.ToInt32(value));

    public void SetText(string key, string value) => ((TextBox)inputs[key]).Text = value;
    public void Note(string text) => Add("", Ui.Label(text, 9.3f, muted: true), label: false);
    public void Enable(string key, bool enabled) => inputs[key].Enabled = enabled;
    public void Action(Button button) => Add("", button, label: false);
    public void Embed(Control control) => Add("", control, label: false);

    public void OnChange(string key, Action change)
    {
        if (inputs[key] is ComboBox combo) combo.SelectedIndexChanged += (_, _) => change();
        if (inputs[key] is CheckBox check) check.CheckedChanged += (_, _) => change();
    }

    public string Value(string key) => inputs[key].Text;
    public bool Checked(string key) => ((CheckBox)inputs[key]).Checked;
    public int Int(string key) => (int)((NumericUpDown)inputs[key]).Value;
    public DateOnly Day(string key) => DateOnly.FromDateTime(((DateTimePicker)inputs[key]).Value);
    public int Minute(string key) => (int)((DateTimePicker)inputs[key]).Value.TimeOfDay.TotalMinutes;
    public int? Selection(string key) => ((ComboBox)inputs[key]).SelectedItem is Choice option ? option.Id : null;
    public int Id(string key) => Selection(key) is > 0 and int id ? id :
        throw new SchoolException(Ui.Az("ChooseValue"), Ui.En("ChooseValue"));
    public T Selected<T>(string key) where T : struct, Enum => (T)Enum.ToObject(typeof(T), Selection(key) ?? 0);

    private void Add(string key, Control control, bool label = true)
    {
        if (key.Length > 0)
        {
            inputs.Add(key, control);
            control.AccessibleName = Ui.T(key);
        }
        if (key.Length > 0)
        {
            if (control is ComboBox or DateTimePicker) Design.StyleInput(control);
            control.TextChanged += (_, _) => Changed();
            if (control is CheckBox box) box.CheckedChanged += (_, _) => Changed();
            if (control is DateTimePicker picker) picker.ValueChanged += (_, _) => Changed();
        }
        var half = key is "FirstName" or "LastName" or "Phone" or "Email" or "Specialization" or "EmployedOn" or "BirthDate" or
            "Gender" or "Class" or "RegistrationNumber" or "Guardian" or "GuardianPhone" or "Date" or "Assessment" or
            "AcademicYear" or "Capacity" or "Term" or "DefaultLanguage" or "DefaultTheme" or "Start" or "Duration" or "StartTime" or
            "Classroom" or "PublicationYear" or "TotalCopies" or "ISBN" or "Category" or "PublishedOn" or "ExpiresOn" or
            "From" or "To" or "Audience" or "Priority" or "MaximumPoints" or "Score" or "AssessmentTitle" or "Day" or "Active" ||
            key == "Assignment" && ClientSize.Width >= 720;
        Control block = control;
        if (label)
        {
            var required = key is "Author" or "Body" or "Category" or "Code" or "SchoolName" or "Classroom" or "FirstName" or "LastName" or "Guardian" or "GuardianPhone" or "Address" or "Class" or "Email" or "Title" or "Username" or "Assignment" or "Subject" or "ISBN" or "BookTitle";
            if (control is SchoolCombo combo)
                combo.DropDownWidth = Math.Min(630, Math.Max(350, ClientSize.Width - 56));
            var title = Ui.Label(Ui.T(key) + (required ? " *" : ""), 9, bold: true);
            title.Margin = new Padding(0, 2, 0, 4);
            var field = new TableLayoutPanel { ColumnCount = 1, RowCount = 2, AutoSize = true, Margin = Padding.Empty };
            field.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            field.Controls.Add(title, 0, 0);
            var input = control is TextBox text ? new InputFrame(text) : control;
            input.Dock = DockStyle.Top;
            input.Margin = Padding.Empty;
            field.Controls.Add(input, 0, 1);
            block = field;
        }
        else if (control is CheckBox) control.Padding = new Padding(6, 21, 0, 0);
        block.Dock = DockStyle.Top;
        block.Margin = new Padding(0, 0, 0, 11);
        block.TabIndex = fields.Controls.Count;
        if (half && previousHalf != null)
        {
            fields.SetColumnSpan(previousHalf, 1);
            previousHalf.Margin = new Padding(0, 0, 8, 11);
            block.Margin = new Padding(8, 0, 0, 11);
            fields.Controls.Add(block, 1, fields.RowCount - 1);
            previousHalf = null;
        }
        else
        {
            fields.Controls.Add(block, 0, fields.RowCount++);
            fields.SetColumnSpan(block, 2);
            previousHalf = half ? block : null;
        }
    }

    private async Task FinishAsync()
    {
        if (saving) return;
        saving = true;
        save.Enabled = cancel.Enabled = scroller.Enabled = false;
        save.Text = Ui.T("Loading");
        try
        {
            if (Submit != null) await Submit();
            saving = false;
            DialogResult = DialogResult.OK;
            Close();
        }
        catch (Exception error)
        {
            validation.Text = Ui.Message(error);
            validation.Visible = true;
            scroller.ScrollControlIntoView(validation);
        }
        finally
        {
            saving = false;
            save.Enabled = cancel.Enabled = scroller.Enabled = true;
            save.Text = Ui.T("Save");
        }
    }
}



