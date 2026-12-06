using System;
using System.Drawing;
using System.Windows.Forms;
using TaskTracker.Models;

namespace TaskTracker.Controls;

// Карточка задачи на доске. Наследуется от Panel (наследование!).
// Умеет: показывать данные задачи, реагировать на клик, начинать перетаскивание,
// показывать контекстное меню "Move to ...".
public class TaskCard : Panel
{
    private static readonly Font TitleFont = new Font("Segoe UI", 10F, FontStyle.Bold);
    private static readonly Font SmallFont = new Font("Segoe UI", 8.5F);
    private static readonly Font SmallBoldFont = new Font("Segoe UI", 8.5F, FontStyle.Bold);

    public TaskItem Task { get; }

    // События: карточка сообщает окну, что на неё нажали / попросили сменить статус
    public event EventHandler Clicked;
    public event Action<Status> MoveRequested;

    private readonly ContextMenuStrip _menu = new ContextMenuStrip();
    private bool _pressed;
    private bool _dragStarted;
    private Point _pressPoint;

    public TaskCard(TaskItem task, Project project)
    {
        Task = task;
        bool overdue = task.IsOverdue();

        Size = new Size(250, 86);
        Margin = new Padding(0, 0, 0, 8);
        BorderStyle = BorderStyle.FixedSingle;
        BackColor = overdue ? Color.FromArgb(255, 235, 235) : Color.White; // просроченные — розовый фон
        Cursor = Cursors.Hand;

        // Название
        var title = new Label
        {
            Text = task.Title,
            Font = TitleFont,
            AutoEllipsis = true, // длинное название обрезается многоточием
            Location = new Point(8, 6),
            Size = new Size(232, 22),
            Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
        };
        Controls.Add(title);

        // Приоритет (цветная плашка)
        var priority = new Label
        {
            Text = task.Priority.ToText(),
            Font = SmallBoldFont,
            ForeColor = Color.White,
            BackColor = PriorityColor(task.Priority),
            AutoSize = true,
            Padding = new Padding(4, 1, 4, 1),
            Location = new Point(8, 34)
        };
        Controls.Add(priority);

        // Срок выполнения (если есть)
        if (task.DueDate.HasValue)
        {
            string text = "Due " + task.DueDate.Value.ToShortDateString(); // формат зависит от локали
            if (overdue) text += " (overdue)";

            var due = new Label
            {
                Text = text,
                Font = overdue ? SmallBoldFont : SmallFont,
                ForeColor = overdue ? Color.Firebrick : Color.DimGray,
                AutoSize = true,
                Anchor = AnchorStyles.Top | AnchorStyles.Right
            };
            due.Location = new Point(Width - 10 - due.PreferredSize.Width, 36);
            Controls.Add(due);
        }

        // Проект (цветная точка + название)
        if (project != null)
        {
            var projectLabel = new Label
            {
                Text = "● " + project.Name,
                Font = SmallFont,
                ForeColor = ColorUtil.FromHex(project.Color),
                AutoEllipsis = true,
                Location = new Point(8, 62),
                Size = new Size(232, 18),
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
            };
            Controls.Add(projectLabel);
        }

        BuildMenu();
        HookChildren(this);
    }

    private static Color PriorityColor(Priority priority)
    {
        switch (priority)
        {
            case Priority.Low: return Color.FromArgb(120, 144, 156);
            case Priority.Medium: return Color.FromArgb(59, 130, 246);
            case Priority.High: return Color.FromArgb(245, 158, 11);
            default: return Color.FromArgb(220, 38, 38); // Critical
        }
    }

    // Контекстное меню (правая кнопка мыши): быстрый способ сменить статус без перетаскивания
    private void BuildMenu()
    {
        foreach (Status status in Enum.GetValues(typeof(Status)))
        {
            Status target = status;
            var item = new ToolStripMenuItem("Move to " + status.ToText());
            item.Enabled = status != Task.Status;
            item.Click += (s, e) => MoveRequested?.Invoke(target);
            _menu.Items.Add(item);
        }
    }

    // Подписываем на мышь саму карточку и все её надписи (иначе клик по тексту не сработает)
    private void HookChildren(Control control)
    {
        control.MouseDown += Card_MouseDown;
        control.MouseMove += Card_MouseMove;
        control.MouseUp += Card_MouseUp;
        control.ContextMenuStrip = _menu;
        foreach (Control child in control.Controls)
        {
            HookChildren(child);
        }
    }

    // Разрешаем "бросать" другие карточки на эту карточку и её надписи
    public void HookDrop(DragEventHandler onEnter, DragEventHandler onDrop)
    {
        EnableDrop(this, onEnter, onDrop);
    }

    private void EnableDrop(Control control, DragEventHandler onEnter, DragEventHandler onDrop)
    {
        control.AllowDrop = true;
        control.DragEnter += onEnter;
        control.DragDrop += onDrop;
        foreach (Control child in control.Controls)
        {
            EnableDrop(child, onEnter, onDrop);
        }
    }

    // ---------- Мышь: отличаем обычный клик от перетаскивания ----------

    private void Card_MouseDown(object sender, MouseEventArgs e)
    {
        if (e.Button != MouseButtons.Left) return;
        _pressed = true;
        _dragStarted = false;
        _pressPoint = Cursor.Position; // координаты на экране, одинаковы для всех надписей
    }

    private void Card_MouseMove(object sender, MouseEventArgs e)
    {
        if (!_pressed || _dragStarted || e.Button != MouseButtons.Left) return;

        Size dragSize = SystemInformation.DragSize;
        Point now = Cursor.Position;
        if (Math.Abs(now.X - _pressPoint.X) >= dragSize.Width ||
            Math.Abs(now.Y - _pressPoint.Y) >= dragSize.Height)
        {
            _dragStarted = true;
            // Начинаем перетаскивание, передаём id задачи
            DoDragDrop(Task.Id, DragDropEffects.Move);
            _pressed = false;
        }
    }

    private void Card_MouseUp(object sender, MouseEventArgs e)
    {
        if (e.Button != MouseButtons.Left) return;
        bool wasClick = _pressed && !_dragStarted;
        _pressed = false;
        if (wasClick) Clicked?.Invoke(this, EventArgs.Empty);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) _menu.Dispose();
        base.Dispose(disposing);
    }
}
