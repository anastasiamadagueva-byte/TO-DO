using System.Drawing;
using System.Windows.Forms;

namespace TaskTracker.Forms;

// Готовые простые окна сообщений: подтверждение, ошибка, информация.
public static class Dialogs
{
    // Окно подтверждения с кнопками Cancel и (okText). Кнопка по умолчанию — Cancel (безопаснее).
    public static bool Confirm(IWin32Window owner, string message, string okText)
    {
        using (var form = new BaseDialog("Task Tracker", 400, 140))
        {
            var label = new Label
            {
                Text = message,
                Location = new Point(16, 16),
                Size = new Size(368, 70)
            };
            var cancel = new Button
            {
                Text = "Cancel",
                DialogResult = DialogResult.Cancel,
                Location = new Point(196, 98),
                Size = new Size(88, 30)
            };
            var ok = new Button
            {
                Text = okText,
                DialogResult = DialogResult.OK,
                Location = new Point(292, 98),
                Size = new Size(92, 30)
            };
            form.Controls.Add(label);
            form.Controls.Add(cancel);
            form.Controls.Add(ok);
            form.AcceptButton = cancel;
            form.CancelButton = cancel;

            return form.ShowDialog(owner) == DialogResult.OK;
        }
    }

    public static void ShowError(IWin32Window owner, string message)
    {
        MessageBox.Show(owner, message, "Task Tracker", MessageBoxButtons.OK, MessageBoxIcon.Error);
    }

    public static void ShowInfo(IWin32Window owner, string message)
    {
        MessageBox.Show(owner, message, "Task Tracker", MessageBoxButtons.OK, MessageBoxIcon.Information);
    }
}
