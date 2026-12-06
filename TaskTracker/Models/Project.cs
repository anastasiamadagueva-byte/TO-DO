using System;
using System.Text.Json.Serialization;

namespace TaskTracker.Models;
// Проект. Содержит только имя и цвет. Остальные поля нужны для внутреннего использования.
// Цвет хранится в формате "#RRGGBB", чтобы его можно было легко использовать в UI.
// Внутренние поля: Id, CreatedAt, UpdatedAt.
// В ToString() возвращается Name, чтобы проект красиво отображался в списках.
// В JSON-файле хранятся только Name и Color, остальные поля нужны для внутреннего использования.

public class Project
{
    [JsonPropertyName("id")]
    public string Id { get; set; }

    [JsonPropertyName("name")]
    public string Name { get; set; }

    [JsonPropertyName("color")]
    public string Color { get; set; }

    [JsonPropertyName("created_at")]// дата и время создания проекта
    public DateTime CreatedAt { get; set; }

    [JsonPropertyName("updated_at")]// дата и время последнего изменения проекта
    public DateTime UpdatedAt { get; set; }

    public override string ToString()// возвращается Name, чтобы проект красиво отображался в списках
    {
        return Name;
    }
}
