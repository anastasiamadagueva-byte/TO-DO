using System;
using System.Text.Json.Serialization;

namespace TaskTracker.Models;

// Задача. Назвали TaskItem, чтобы не путать с системным классом Task.
// В JSON-файле хранятся только Title, Description, ProjectId, Status, Priority, DueDate.
// Остальные поля нужны для внутреннего использования.
// Внутренние поля: Id, CreatedAt, UpdatedAt, SortOrder.
// В ToString() возвращается Title, чтобы задача красиво отображалась в списках.
// В IsOverdue() проверяется, просрочена ли задача (срок прошёл, а статус не DONE).
// В IsOverdue() не учитывается время, только дата.
// В IsOverdue() null = срока нет, значит задача не просрочена.
// В IsOverdue() сравнивается только дата, без времени.
// В IsOverdue() сравнивается с DateTime.Today, чтобы учитывать только дату, без времени.

public class TaskItem
{
    [JsonPropertyName("id")] // уникальный идентификатор задачи (GUID)
    public string Id { get; set; }

    [JsonPropertyName("title")]
    public string Title { get; set; } = "";// название задачи (не может быть пустым)

    [JsonPropertyName("description")]// описание задачи (может быть пустым)
    public string Description { get; set; } = "";

    // null = задача без проекта
    [JsonPropertyName("project_id")]// идентификатор проекта, к которому относится задача (может быть null)
    public string ProjectId { get; set; }

    [JsonPropertyName("status")]// статус задачи (по умолчанию ToDo)
    public Status Status { get; set; } = Status.ToDo;

    [JsonPropertyName("priority")]// приоритет задачи (по умолчанию Medium)
    public Priority Priority { get; set; } = Priority.Medium;

    // Срок выполнения (только дата). null = срока нет
    [JsonPropertyName("due_date")]// срок выполнения задачи (может быть null)
    public DateTime? DueDate { get; set; }

    [JsonPropertyName("created_at")]// дата и время создания задачи
    public DateTime CreatedAt { get; set; }

    [JsonPropertyName("updated_at")]// дата и время последнего изменения задачи
    public DateTime UpdatedAt { get; set; }

    // Порядок карточки в колонке (меньше = выше)
    [JsonPropertyName("sort_order")]// порядок карточки в колонке (меньше = выше)
    public int SortOrder { get; set; }

 
    public bool IsOverdue()// метод просрочена ли задача
    {
        return DueDate.HasValue && DueDate.Value.Date < DateTime.Today && Status != Status.Done;
    }//три условия 1. срок выполнения задачи не равен null, 2. срок выполнения задачи меньше текущей даты, 3. статус задачи не равен DONE
}
