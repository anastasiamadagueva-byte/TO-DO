using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using TaskTracker.Controls;
using TaskTracker.Models;
using TaskTracker.Services;

namespace TaskTracker.Forms;

// Главное окно: сверху кнопка "+ New Task", поиск и Settings;
// слева список проектов; в центре Kanban-доска из трёх колонок.
public class MainForm : BaseForm
{
    private readonly DataStore _store;

    // Специальный пункт списка "All Tasks" (не настоящий проект)
    private readonly Project _allTasks = new Project { Id = "", Name = "All Tasks", Color = "#808080" };
    private bool _updatingList;

    // Элементы интерфейса
    private TextBox _searchBox;
    private ListBox _projectList;
    private Label _noProjectsLabel;
    private Button _editProjectButton;
    private Button _deleteProjectButton;
    private Panel _boardHost;
    private TableLayoutPanel _board;
    private Label _emptyLabel;

    // Три колонки доски: для каждого статуса своя панель и свой заголовок
    private readonly Dictionary<Status, FlowLayoutPanel> _columns = new Dictionary<Status, FlowLayoutPanel>();
    private readonly Dictionary<Status, Label> _headers = new Dictionary<Status, Label>();

    public MainForm(DataStore store)
    {
        _store = store;
        BuildUi();
        RefreshProjects(null);
        RefreshBoard();
    }

    // Текущий выбранный проект (или "All Tasks")
    private Project SelectedProject
    {
        get { return _projectList.SelectedItem as Project ?? _allTasks; }
    }

    // =====================================================================
    //  Построение интерфейса
    // =====================================================================

    private void BuildUi()
    {
        Text = "Task Tracker";
        ClientSize = new Size(1100, 680);
        MinimumSize = new Size(850, 500);
        StartPosition = FormStartPosition.CenterScreen;

        // Корневая таблица: 2 строки x 2 колонки
        var root = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 2 };
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 230));
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 54));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        Control topBar = BuildTopBar();
        root.Controls.Add(topBar, 0, 0);
        root.SetColumnSpan(topBar, 2); // верхняя панель на обе колонки
        root.Controls.Add(BuildSidebar(), 0, 1);
        root.Controls.Add(BuildBoard(), 1, 1);

        Controls.Add(root);
    }

    private Control BuildTopBar()
    {
        var bar = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 4,
            RowCount = 1,
            Padding = new Padding(8, 8, 8, 4)
        };
        bar.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 120));
        bar.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 320));
        bar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        bar.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 100));

        var newTaskButton = new Button { Text = "+ New Task", Dock = DockStyle.Fill };
        newTaskButton.Click += (s, e) => NewTask();

        _searchBox = new TextBox
        {
            PlaceholderText = "Search tasks...",
            Anchor = AnchorStyles.Left | AnchorStyles.Right
        };
        _searchBox.TextChanged += (s, e) => RefreshBoard(); // поиск "на лету"

        var settingsButton = new Button { Text = "Settings", Dock = DockStyle.Fill };
        settingsButton.Click += (s, e) => OpenSettings();

        bar.Controls.Add(newTaskButton, 0, 0);
        bar.Controls.Add(_searchBox, 1, 0);
        bar.Controls.Add(settingsButton, 3, 0);
        return bar;
    }

    private Control BuildSidebar()
    {
        var panel = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 5,
            Padding = new Padding(8, 0, 4, 8)
        };
        panel.RowStyles.Add(new RowStyle(SizeType.Absolute, 28));  // заголовок
        panel.RowStyles.Add(new RowStyle(SizeType.Percent, 100));  // список проектов
        panel.RowStyles.Add(new RowStyle(SizeType.AutoSize));      // "No projects yet"
        panel.RowStyles.Add(new RowStyle(SizeType.AutoSize));      // + Create Project
        panel.RowStyles.Add(new RowStyle(SizeType.AutoSize));      // Edit / Delete

        var header = new Label
        {
            Text = "PROJECTS",
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleLeft,
            ForeColor = Color.DimGray,
            Font = new Font(Font, FontStyle.Bold)
        };

        _projectList = new ListBox
        {
            Dock = DockStyle.Fill,
            DrawMode = DrawMode.OwnerDrawFixed, // сами рисуем элементы (цветная точка)
            ItemHeight = 28,
            IntegralHeight = false
        };
        _projectList.DrawItem += DrawProjectItem;
        _projectList.SelectedIndexChanged += (s, e) =>
        {
            if (_updatingList) return;
            UpdateProjectButtons();
            RefreshBoard();
        };

        _noProjectsLabel = new Label
        {
            Text = "No projects yet.\nCreate a project to organize your tasks.",
            Dock = DockStyle.Top,
            Height = 54,
            ForeColor = Color.DimGray
        };

        var createButton = new Button { Text = "+ Create Project", Dock = DockStyle.Top, Height = 32 };
        createButton.Click += (s, e) => CreateProject();

        var smallButtons = new TableLayoutPanel { Dock = DockStyle.Top, Height = 34, ColumnCount = 2, RowCount = 1 };
        smallButtons.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        smallButtons.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        _editProjectButton = new Button { Text = "Edit", Dock = DockStyle.Fill };
        _deleteProjectButton = new Button { Text = "Delete", Dock = DockStyle.Fill };
        _editProjectButton.Click += (s, e) => EditProject();
        _deleteProjectButton.Click += (s, e) => DeleteProject();
        smallButtons.Controls.Add(_editProjectButton, 0, 0);
        smallButtons.Controls.Add(_deleteProjectButton, 1, 0);

        panel.Controls.Add(header, 0, 0);
        panel.Controls.Add(_projectList, 0, 1);
        panel.Controls.Add(_noProjectsLabel, 0, 2);
        panel.Controls.Add(createButton, 0, 3);
        panel.Controls.Add(smallButtons, 0, 4);
        return panel;
    }

    private Control BuildBoard()
    {
        _boardHost = new Panel { Dock = DockStyle.Fill };

        _board = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 3,
            RowCount = 2,
            Padding = new Padding(4, 0, 8, 8)
        };
        for (int i = 0; i < 3; i++)
        {
            _board.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.33F));
        }
        _board.RowStyles.Add(new RowStyle(SizeType.Absolute, 30));
        _board.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        // По одной колонке на каждый статус: TO DO, IN PROGRESS, DONE
        int column = 0;
        foreach (Status status in Enum.GetValues(typeof(Status)))
        {
            Status columnStatus = status;

            var header = new Label
            {
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleLeft,
                Font = new Font(Font, FontStyle.Bold),
                Padding = new Padding(6, 0, 0, 0)
            };

            var flow = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.TopDown,
                WrapContents = false,
                AutoScroll = true,
                BackColor = Color.FromArgb(238, 240, 244),
                Padding = new Padding(6),
                Margin = new Padding(4, 0, 4, 0),
                AllowDrop = true // сюда можно бросать карточки
            };
            flow.DragEnter += Board_DragEnter;
            flow.DragDrop += (s, e) => Board_DragDrop(columnStatus, e);
            flow.Resize += (s, e) => ResizeCards(flow);

            _headers[status] = header;
            _columns[status] = flow;
            _board.Controls.Add(header, column, 0);
            _board.Controls.Add(flow, column, 1);
            column++;
        }

        // Надпись для пустых состояний (когда задач нет)
        _emptyLabel = new Label
        {
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleCenter,
            ForeColor = Color.DimGray,
            Font = new Font("Segoe UI", 13F),
            Visible = false
        };

        _boardHost.Controls.Add(_board);
        _boardHost.Controls.Add(_emptyLabel);
        return _boardHost;
    }

    // Рисуем элемент списка проектов: цветная точка + название
    private void DrawProjectItem(object sender, DrawItemEventArgs e)
    {
        if (e.Index < 0) return;
        var project = (Project)_projectList.Items[e.Index];

        e.DrawBackground();
        bool selected = (e.State & DrawItemState.Selected) != 0;
        Color textColor = selected ? SystemColors.HighlightText : SystemColors.ControlText;

        int x = e.Bounds.Left + 8;
        if (project != _allTasks)
        {
            using (var brush = new SolidBrush(ColorUtil.FromHex(project.Color)))
            {
                e.Graphics.FillEllipse(brush, x, e.Bounds.Top + 9, 10, 10);
            }
            x += 18;
        }
        TextRenderer.DrawText(e.Graphics, project.Name, e.Font, new Point(x, e.Bounds.Top + 4), textColor);
    }

    // =====================================================================
    //  Обновление экрана
    // =====================================================================

    // Перезаполняет список проектов. selectId — какой проект выбрать (null = оставить текущий).
    private void RefreshProjects(string selectId)
    {
        string keepId = selectId ?? (_projectList.SelectedItem as Project)?.Id ?? "";

        _updatingList = true;
        _projectList.Items.Clear();
        _projectList.Items.Add(_allTasks);
        foreach (Project project in _store.Data.Projects)
        {
            _projectList.Items.Add(project);
        }

        int index = 0;
        for (int i = 0; i < _projectList.Items.Count; i++)
        {
            if (((Project)_projectList.Items[i]).Id == keepId) index = i;
        }
        _projectList.SelectedIndex = index;
        _updatingList = false;

        _noProjectsLabel.Visible = _store.Data.Projects.Count == 0;
        UpdateProjectButtons();
    }

    // Edit / Delete доступны только для настоящего проекта
    private void UpdateProjectButtons()
    {
        bool realProject = SelectedProject != _allTasks;
        _editProjectButton.Enabled = realProject;
        _deleteProjectButton.Enabled = realProject;
    }

    // Перерисовывает все карточки на доске с учётом выбранного проекта и поиска
    private void RefreshBoard()
    {
        string search = _searchBox.Text.Trim();
        List<TaskItem> tasks = _store.GetTasks(SelectedProject.Id, search);

        // Пустые состояния
        string emptyText = null;
        if (_store.Data.Tasks.Count == 0)
            emptyText = "No tasks yet.\nCreate your first task.";
        else if (tasks.Count == 0)
            emptyText = search.Length > 0 ? "No tasks found." : "No tasks in this project.";

        _emptyLabel.Text = emptyText ?? "";
        _emptyLabel.Visible = emptyText != null;
        _board.Visible = emptyText == null;

        // Убираем старые карточки
        foreach (FlowLayoutPanel flow in _columns.Values)
        {
            flow.SuspendLayout();
            while (flow.Controls.Count > 0)
            {
                Control old = flow.Controls[0];
                flow.Controls.RemoveAt(0);
                old.Dispose();
            }
        }

        // Создаём новые и считаем, сколько задач в каждой колонке
        var counts = new Dictionary<Status, int>();
        foreach (Status status in _columns.Keys) counts[status] = 0;

        foreach (TaskItem task in tasks)
        {
            AddCard(task);
            counts[task.Status]++;
        }

        foreach (FlowLayoutPanel flow in _columns.Values)
        {
            flow.ResumeLayout();
            ResizeCards(flow);
        }

        foreach (Status status in _headers.Keys)
        {
            _headers[status].Text = status.ToText() + "  (" + counts[status] + ")";
        }
    }

    private void AddCard(TaskItem task)
    {
        Status column = task.Status;
        FlowLayoutPanel flow = _columns[column];

        var card = new TaskCard(task, _store.FindProject(task.ProjectId));
        card.Width = CardWidth(flow);

        // BeginInvoke: выполняем действие чуть позже, когда обработчик мыши уже закончился,
        // потому что при обновлении доски эта самая карточка будет удалена.
        card.Clicked += (s, e) => BeginInvoke(new Action(() => EditTask(task)));
        card.MoveRequested += newStatus => BeginInvoke(new Action(() => MoveTask(task, newStatus)));
        card.HookDrop(Board_DragEnter, (s, e) => Board_DragDrop(column, e));

        flow.Controls.Add(card);
    }

    private int CardWidth(FlowLayoutPanel flow)
    {
        // резервируем место под вертикальную полосу прокрутки
        int width = flow.ClientSize.Width - flow.Padding.Horizontal - SystemInformation.VerticalScrollBarWidth - 4;
        return Math.Max(120, width);
    }

    private void ResizeCards(FlowLayoutPanel flow)
    {
        int width = CardWidth(flow);
        foreach (Control card in flow.Controls)
        {
            card.Width = width;
        }
    }

    // =====================================================================
    //  Drag & Drop (перетаскивание карточек)
    // =====================================================================

    private void Board_DragEnter(object sender, DragEventArgs e)
    {
        e.Effect = e.Data.GetDataPresent(typeof(string)) ? DragDropEffects.Move : DragDropEffects.None;
    }

    private void Board_DragDrop(Status status, DragEventArgs e)
    {
        string taskId = e.Data.GetData(typeof(string)) as string;
        TaskItem task = _store.FindTask(taskId);
        if (task == null) return;

        // Определяем место вставки: перед первой карточкой, чья середина ниже курсора
        FlowLayoutPanel flow = _columns[status];
        Point point = flow.PointToClient(new Point(e.X, e.Y));
        TaskItem before = null;
        foreach (Control control in flow.Controls)
        {
            var card = control as TaskCard;
            if (card != null && card.Task != task && point.Y < card.Top + card.Height / 2)
            {
                before = card.Task;
                break;
            }
        }

        SafeRun(() => _store.MoveTask(task, status, before)); // автосохранение внутри MoveTask
        BeginInvoke(new Action(RefreshBoard));
    }

    private void MoveTask(TaskItem task, Status newStatus)
    {
        SafeRun(() => _store.MoveTask(task, newStatus, null));
        RefreshBoard();
    }

    // =====================================================================
    //  Задачи
    // =====================================================================

    private void NewTask()
    {
        using (var form = new TaskForm(_store, null, SelectedProject.Id))
        {
            if (form.ShowDialog(this) != DialogResult.OK) return;

            var task = new TaskItem();
            form.ApplyTo(task);
            SafeRun(() => _store.AddTask(task));
        }
        RefreshBoard();
    }

    private void EditTask(TaskItem task)
    {
        using (var form = new TaskForm(_store, task, null))
        {
            DialogResult result = form.ShowDialog(this);

            if (form.DeleteRequested)
            {
                SafeRun(() => _store.DeleteTask(task));
            }
            else if (result == DialogResult.OK)
            {
                form.ApplyTo(task);
                SafeRun(() => _store.UpdateTask(task));
            }
        }
        RefreshBoard();
    }

    // =====================================================================
    //  Проекты
    // =====================================================================

    private void CreateProject()
    {
        using (var form = new ProjectForm(null))
        {
            if (form.ShowDialog(this) != DialogResult.OK) return;

            Project created = null;
            SafeRun(() => created = _store.AddProject(form.ProjectName, form.ProjectColor));
            RefreshProjects(created?.Id);
        }
        RefreshBoard();
    }

    private void EditProject()
    {
        Project project = SelectedProject;
        if (project == _allTasks) return;

        using (var form = new ProjectForm(project))
        {
            if (form.ShowDialog(this) != DialogResult.OK) return;
            SafeRun(() => _store.UpdateProject(project, form.ProjectName, form.ProjectColor));
        }
        RefreshProjects(project.Id);
        RefreshBoard();
    }

    private void DeleteProject()
    {
        Project project = SelectedProject;
        if (project == _allTasks) return;

        string message = "Delete project \"" + project.Name + "\"?\nIts tasks will stay without a project.";
        if (!Dialogs.Confirm(this, message, "Delete")) return;

        SafeRun(() => _store.DeleteProject(project));
        RefreshProjects(null);
        RefreshBoard();
    }

    // =====================================================================
    //  Настройки и ошибки
    // =====================================================================

    private void OpenSettings()
    {
        using (var form = new SettingsForm(_store))
        {
            form.ShowDialog(this);
            if (form.DataChanged)
            {
                // после импорта данные заменены целиком — обновляем всё
                RefreshProjects("");
                RefreshBoard();
            }
        }
    }

    // Выполняет действие и показывает понятную ошибку, если сохранить не удалось
    private void SafeRun(Action action)
    {
        try
        {
            action();
        }
        catch (Exception ex)
        {
            Dialogs.ShowError(this, "Could not save your changes.\n\n" + ex.Message);
        }
    }
}
