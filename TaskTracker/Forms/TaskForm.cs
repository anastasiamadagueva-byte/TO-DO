using System;
using System.Drawing;
using System.Windows.Forms;
using TaskTracker.Models;
using TaskTracker.Services;

namespace TaskTracker.Forms;

// Окно создания / редактирования задачи.
// Само ничего не сохраняет: главное окно после закрытия вызывает ApplyTo() и DataStore.
public class TaskForm : BaseDialog
{
    // Пункт "без проекта" в выпадающем списке
    private readonly Project _noProject = new Project { Id = "", Name = "(No project)" };

    private readonly TextBox _titleBox;
    private readonly TextBox _descriptionBox;
    private readonly ComboBox _projectBox;
    private readonly ComboBox _priorityBox;
    private readonly CheckBox _dueCheck;
    private readonly DateTimePicker _duePicker;

    // Становится true, если пользователь подтвердил удаление
    public bool DeleteRequested { get; private set; }

    // task == null -> создание новой задачи, иначе редактирование
    // defaultProjectId -> какой проект выбрать заранее при создании
    public TaskForm(DataStore store, TaskItem task, string defaultProjectId)
        : base(task == null ? "New Task" : "Edit Task", 440, 440)
    {
        bool isNew = task == null;

        // Title
        Controls.Add(new Label { Text = "Title", AutoSize = true, Location = new Point(16, 14) });
        _titleBox = new TextBox { Location = new Point(16, 36), Size = new Size(408, 25), MaxLength = 200 };
        Controls.Add(_titleBox);

        // Description
        Controls.Add(new Label { Text = "Description", AutoSize = true, Location = new Point(16, 72) });
        _descriptionBox = new TextBox
        {
            Location = new Point(16, 94),
            Size = new Size(408, 130),
            Multiline = true,
            AcceptsReturn = true,
            ScrollBars = ScrollBars.Vertical,
            MaxLength = 10000
        };
        Controls.Add(_descriptionBox);

        // Project
        Controls.Add(new Label { Text = "Project", AutoSize = true, Location = new Point(16, 236) });
        _projectBox = new ComboBox { Location = new Point(16, 258), Size = new Size(196, 25), DropDownStyle = ComboBoxStyle.DropDownList };
        _projectBox.Items.Add(_noProject);
        foreach (Project project in store.Data.Projects)
        {
            _projectBox.Items.Add(project);
        }
        Controls.Add(_projectBox);

        // Priority
        Controls.Add(new Label { Text = "Priority", AutoSize = true, Location = new Point(228, 236) });
        _priorityBox = new ComboBox { Location = new Point(228, 258), Size = new Size(196, 25), DropDownStyle = ComboBoxStyle.DropDownList };
        foreach (Priority priority in Enum.GetValues(typeof(Priority)))
        {
            _priorityBox.Items.Add(priority);
        }
        Controls.Add(_priorityBox);

        // Due date: галочка + стандартный календарь
        _dueCheck = new CheckBox { Text = "Due Date", AutoSize = true, Location = new Point(16, 300) };
        _duePicker = new DateTimePicker
        {
            Location = new Point(16, 326),
            Size = new Size(196, 25),
            Format = DateTimePickerFormat.Short, // формат даты берётся из настроек Windows
            Enabled = false
        };
        _dueCheck.CheckedChanged += (s, e) => _duePicker.Enabled = _dueCheck.Checked;
        Controls.Add(_dueCheck);
        Controls.Add(_duePicker);

        // Заполняем поля
        string projectId = isNew ? defaultProjectId : task.ProjectId;
        _projectBox.SelectedIndex = 0;
        for (int i = 0; i < _projectBox.Items.Count; i++)
        {
            if (((Project)_projectBox.Items[i]).Id == (projectId ?? ""))
            {
                _projectBox.SelectedIndex = i;
            }
        }

        _priorityBox.SelectedItem = isNew ? Priority.Medium : task.Priority;

        if (!isNew)
        {
            _titleBox.Text = task.Title;
            _descriptionBox.Text = task.Description.Replace("\r\n", "\n").Replace("\n", "\r\n");
            if (task.DueDate.HasValue)
            {
                DateTime date = task.DueDate.Value;
                if (date < _duePicker.MinDate || date > _duePicker.MaxDate) date = DateTime.Today;
                _duePicker.Value = date;
                _dueCheck.Checked = true;
            }
        }

        // Кнопки
        var cancel = new Button
        {
            Text = "Cancel",
            DialogResult = DialogResult.Cancel,
            Location = new Point(236, 394),
            Size = new Size(84, 32)
        };
        var save = new Button
        {
            Text = isNew ? "Create Task" : "Save",
            Location = new Point(328, 394),
            Size = new Size(96, 32)
        };
        save.Click += SaveClicked;
        Controls.Add(cancel);
        Controls.Add(save);
        AcceptButton = save;
        CancelButton = cancel;

        if (!isNew)
        {
            var delete = new Button { Text = "Delete", Location = new Point(16, 394), Size = new Size(84, 32) };
            delete.Click += DeleteClicked;
            Controls.Add(delete);
        }
    }

    private void SaveClicked(object sender, EventArgs e)
    {
        if (_titleBox.Text.Trim().Length == 0)
        {
            Dialogs.ShowError(this, "Please enter a title for the task.");
            return;
        }
        DialogResult = DialogResult.OK; // закрывает окно
    }

    private void DeleteClicked(object sender, EventArgs e)
    {
        if (Dialogs.Confirm(this, "Delete this task?", "Delete"))
        {
            DeleteRequested = true;
            DialogResult = DialogResult.OK;
        }
    }

    // Переносит значения из полей формы в объект задачи
    public void ApplyTo(TaskItem task)
    {
        task.Title = _titleBox.Text.Trim();
        task.Description = _descriptionBox.Text;

        string projectId = ((Project)_projectBox.SelectedItem).Id;
        task.ProjectId = projectId == "" ? null : projectId;

        task.Priority = (Priority)_priorityBox.SelectedItem;
        task.DueDate = _dueCheck.Checked ? _duePicker.Value.Date : (DateTime?)null;
    }
}
