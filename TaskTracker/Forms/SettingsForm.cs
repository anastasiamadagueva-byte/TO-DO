using System;
using System.Drawing;
using System.Windows.Forms;
using TaskTracker.Models;
using TaskTracker.Services;

namespace TaskTracker.Forms;

// Минимальные настройки: экспорт, импорт и информация о программе.
public class SettingsForm : BaseDialog
{
    private readonly DataStore _store;

    // Главное окно проверяет это поле: если true — нужно перерисовать доску
    public bool DataChanged { get; private set; }

    public SettingsForm(DataStore store) : base("Settings", 340, 270)
    {
        _store = store;

        var dataTitle = new Label { Text = "Data", AutoSize = true, Location = new Point(16, 14), Font = new Font(Font, FontStyle.Bold) };
        var exportButton = new Button { Text = "Export Data", Location = new Point(16, 42), Size = new Size(160, 32) };
        var importButton = new Button { Text = "Import Data", Location = new Point(16, 84), Size = new Size(160, 32) };
        exportButton.Click += ExportClicked;
        importButton.Click += ImportClicked;

        var aboutTitle = new Label { Text = "About", AutoSize = true, Location = new Point(16, 140), Font = new Font(Font, FontStyle.Bold) };
        var aboutText = new Label { Text = "Task Tracker\nVersion 1.0.0", AutoSize = true, Location = new Point(16, 164) };

        var close = new Button { Text = "Close", DialogResult = DialogResult.Cancel, Location = new Point(236, 224), Size = new Size(88, 30) };

        Controls.Add(dataTitle);
        Controls.Add(exportButton);
        Controls.Add(importButton);
        Controls.Add(aboutTitle);
        Controls.Add(aboutText);
        Controls.Add(close);
        CancelButton = close;
    }

    // ---------- Export ----------
    private void ExportClicked(object sender, EventArgs e)
    {
        using (var dialog = new SaveFileDialog())
        {
            dialog.Filter = "JSON files (*.json)|*.json";
            dialog.DefaultExt = "json";
            dialog.FileName = "task-tracker-backup-" + DateTime.Now.ToString("yyyy-MM-dd") + ".json";
            if (dialog.ShowDialog(this) != DialogResult.OK) return;

            try
            {
                _store.Export(dialog.FileName);
                Dialogs.ShowInfo(this, "Data exported successfully.");
            }
            catch (Exception ex)
            {
                Dialogs.ShowError(this, "Could not export data.\n\n" + ex.Message);
            }
        }
    }

    // ---------- Import ----------
    private void ImportClicked(object sender, EventArgs e)
    {
        using (var dialog = new OpenFileDialog())
        {
            dialog.Filter = "JSON files (*.json)|*.json";
            if (dialog.ShowDialog(this) != DialogResult.OK) return;

            // 1. Сначала читаем и проверяем файл. Текущие данные пока НЕ трогаем.
            AppData newData;
            try
            {
                newData = DataStore.ReadFile(dialog.FileName);
            }
            catch (Exception ex)
            {
                Dialogs.ShowError(this, "This file cannot be imported. Your data was not changed.\n\n" + ex.Message);
                return;
            }

            // 2. Предупреждение
            if (!Dialogs.Confirm(this, "Importing this backup will replace your current data. Continue?", "Continue"))
                return;

            // 3. Заменяем данные
            try
            {
                _store.ReplaceAll(newData);
                DataChanged = true;
                Dialogs.ShowInfo(this, "Import completed.");
            }
            catch (Exception ex)
            {
                Dialogs.ShowError(this, "Could not import data. Your data was not changed.\n\n" + ex.Message);
            }
        }
    }
}
