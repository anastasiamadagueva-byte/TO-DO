using System;
using System.Windows.Forms;
using TaskTracker.Forms;
using TaskTracker.Services;

namespace TaskTracker;

// Точка входа в приложение.
static class Program
{
    [STAThread]
    static void Main()
    {
        Application.SetHighDpiMode(HighDpiMode.SystemAware);
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);

        // 1. Создаём хранилище и загружаем данные из JSON-файла
        var store = new DataStore();
        string warning;
        try
        {
            warning = store.Load();
        }
        catch (Exception ex)
        {
            MessageBox.Show("Could not open the data file.\n\n" + ex.Message,
                "Task Tracker", MessageBoxButtons.OK, MessageBoxIcon.Error);
            return;
        }

        // Если файл данных был повреждён, говорим об этом пользователю
        if (warning != null)
        {
            MessageBox.Show(warning, "Task Tracker", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }

        // 2. Запускаем главное окно
        Application.Run(new MainForm(store));
    }
}
