using System.Drawing;
using System.Windows.Forms;

namespace TaskTracker.Forms;

// Общий предок всех окон: единый шрифт и масштабирование под DPI.
public class BaseForm : Form
{
    public BaseForm()
    {
        AutoScaleDimensions = new SizeF(96F, 96F);
        AutoScaleMode = AutoScaleMode.Dpi;
        Font = new Font("Segoe UI", 9.5F);
    }
}

// Общий предок маленьких диалоговых окон (без кнопок развернуть/свернуть, по центру родителя).
public class BaseDialog : BaseForm
{
    public BaseDialog(string title, int width, int height)
    {
        Text = title;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.CenterParent;
        ClientSize = new Size(width, height);
    }
}
