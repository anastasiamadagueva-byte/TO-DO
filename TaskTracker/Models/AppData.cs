using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace TaskTracker.Models;


public class AppData//
{
    public const int CurrentVersion = 1;

    [JsonPropertyName("version")]
    public int Version { get; set; }

    [JsonPropertyName("projects")]
    public List<Project> Projects { get; set; }// список проектов

    [JsonPropertyName("tasks")]
    public List<TaskItem> Tasks { get; set; }// список задач

    public static AppData CreateEmpty()// метод для создания пустого объекта AppData
    {
        return new AppData
        {
            Version = CurrentVersion,
            Projects = new List<Project>(),
            Tasks = new List<TaskItem>()
        };
    }
}
