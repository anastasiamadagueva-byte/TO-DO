using System.Drawing;
using System.Windows.Forms;
using TaskTracker.Controls;
using TaskTracker.Models;

namespace TaskTracker.Forms;

// Окно создания / редактирования проекта: название + цвет.
public class ProjectForm : BaseDialog
{
    private readonly TextBox _nameBox;
    private readonly Panel _colorPreview;
    private string _color = "#3B82F6";

    public string ProjectName
    {
        get { return _nameBox.Text.Trim(); }
    }

    public string ProjectColor
    {
        get { return _color; }
    }

    // project == null -> создание, иначе редактирование
    public ProjectForm(Project project)
        : base(project == null ? "New Project" : "Edit Project", 340, 190)
    {
        if (project != null) _color = project.Color;

        Controls.Add(new Label { Text = "Name", AutoSize = true, Location = new Point(16, 14) });
        _nameBox = new TextBox
        {
            Location = new Point(16, 36),
            Size = new Size(308, 25),
            MaxLength = 100,
            Text = project == null ? "" : project.Name
        };
        Controls.Add(_nameBox);

        Controls.Add(new Label { Text = "Color", AutoSize = true, Location = new Point(16, 76) });
        _colorPreview = new Panel
        {
            Location = new Point(16, 98),
            Size = new Size(30, 30),
            BorderStyle = BorderStyle.FixedSingle,
            BackColor = ColorUtil.FromHex(_color)
        };
        Controls.Add(_colorPreview);

        var colorButton = new Button { Text = "Choose color...", Location = new Point(56, 98), Size = new Size(130, 30) };
        colorButton.Click += ChooseColor;
        Controls.Add(colorButton);

        var cancel = new Button
        {
            Text = "Cancel",
            DialogResult = DialogResult.Cancel,
            Location = new Point(144, 146),
            Size = new Size(88, 30)
        };
        var save = new Button
        {
            Text = project == null ? "Create" : "Save",
            Location = new Point(240, 146),
            Size = new Size(84, 30)
        };
        save.Click += SaveClicked;
        Controls.Add(cancel);
        Controls.Add(save);
        AcceptButton = save;
        CancelButton = cancel;
    }

    private void ChooseColor(object sender, System.EventArgs e)
    {
        using (var dialog = new ColorDialog())
        {
            dialog.Color = _colorPreview.BackColor;
            dialog.FullOpen = true;
            if (dialog.ShowDialog(this) == DialogResult.OK)
            {
                _color = ColorUtil.ToHex(dialog.Color);
                _colorPreview.BackColor = dialog.Color;
            }
        }
    }

    private void SaveClicked(object sender, System.EventArgs e)
    {
        if (ProjectName.Length == 0)
        {
            Dialogs.ShowError(this, "Please enter a project name.");
            return;
        }
        DialogResult = DialogResult.OK; // закрывает окно
    }
}
