using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;
using TaskTracker.Models;

namespace TaskTracker.Services;


public class DataStore
{
    private const string DefaultColor = "#3B82F6";

    
    private static readonly JsonSerializerOptions JsonOptions = new JsonSerializerOptions  //настройка сериализации JSON: красивый вид, enum записываем словами ("InProgress"), а не числами
    {
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter(null, false) }
    };

    private readonly string _filePath; 

    public AppData Data { get; private set; } //создаем объект типа AppData, который будет хранить все данные приложения (список проектов и задач)

    public DataStore()//конструктор класса DataStore, который создаёт папку для хранения данных и инициализирует объект AppData
    {
        string folder = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "TaskTracker");
        Directory.CreateDirectory(folder);
        _filePath = Path.Combine(folder, "data.json");
        Data = AppData.CreateEmpty();
    }

    // ---------- Загрузка и сохранение ----------

    
    public string Load() // метод загружает данные из файла json
    {
        
        if (!File.Exists(_filePath))// Если файла нет, создаём пустую базу
        {
            Data = AppData.CreateEmpty();
            Save();
            return null;
        }

        try// Читаем файл и проверяем его. Если всё хорошо — возвращаем null.
        {
            Data = ReadFile(_filePath);
            return null;
        }
        catch (Exception)// Если файл повреждён, переименовываем его и создаём новый пустой файл
        {
            
            string brokenPath = Path.Combine(Path.GetDirectoryName(_filePath),
                "data.broken-" + DateTime.Now.ToString("yyyyMMdd-HHmmss") + ".json");
            File.Move(_filePath, brokenPath);
            Data = AppData.CreateEmpty();
            Save();
            return "The data file was damaged.\nA copy was saved as:\n" + brokenPath +
                   "\n\nA new empty database has been created.";
        }
    }

    public void Save() //метод сохрания данных в файл json
    {
        string json = JsonSerializer.Serialize(Data, JsonOptions);

        // Сначала пишем во временный файл, потом заменяем основной.
        string tempPath = _filePath + ".tmp";
        File.WriteAllText(tempPath, json);
        File.Move(tempPath, _filePath, true);
    }

    // ---------- чтение и проверка файла (используется и при загрузке, и при импорте) ----------

    public static AppData ReadFile(string path) //метод перезапичывет данные из файла json в строку и вызывает метод ParseAndValidate для проверки корректности данных
    {
        return ParseAndValidate(File.ReadAllText(path));
    }

    public static AppData ParseAndValidate(string json)// метод возвращает объект AppData из строки json, проверяет корректность данных и выбрасывает исключения при ошибках
                                                       //при этом не не знает о файлах json, а только о данных в виде строки
    {
        AppData data;
        try
        {
            data = JsonSerializer.Deserialize<AppData>(json, JsonOptions);//десериализуем строку json в объект AppData
        }
        catch (JsonException)// если файл некоректный, выбрасываем исключение с сообщением о том, что файл не является валидным JSON или содержит неверные значения
        {               
            throw new InvalidDataException(
                "The file is not valid JSON, or it contains wrong values (for example, an unknown status or priority).");
        }

        if (data == null) throw new InvalidDataException("The file is empty.");//проверка на пустоту файла
        if (data.Version != AppData.CurrentVersion) throw new InvalidDataException("The file has a missing or unsupported \"version\".");//проверка на версию файла
        if (data.Projects == null) throw new InvalidDataException("The file has no \"projects\" list.");//проверка на наличие списка проектов
        if (data.Tasks == null) throw new InvalidDataException("The file has no \"tasks\" list.");//проверка на наличие списка задач

        // проверяем проекты
        var projectIds = new HashSet<string>();
        foreach (Project project in data.Projects)
        {
            if (project == null || string.IsNullOrWhiteSpace(project.Id)) // нет id или пустой id - ошибка
                throw new InvalidDataException("One of the projects has no id.");
            if (string.IsNullOrWhiteSpace(project.Name))// нет имени или пустое имя - ошибка
                throw new InvalidDataException("One of the projects has no name.");
            if (!projectIds.Add(project.Id))// если id уже есть в HashSet - ошибка
                throw new InvalidDataException("Two projects have the same id.");
            if (string.IsNullOrWhiteSpace(project.Color))// если цвет пустой - присваиваем дефолтный цвет
                project.Color = DefaultColor;
        }

        //проверяем задачи
        var taskIds = new HashSet<string>();
        foreach (TaskItem task in data.Tasks)
        {
            if (task == null || string.IsNullOrWhiteSpace(task.Id))// нет id или пустой id - ошибка
                throw new InvalidDataException("One of the tasks has no id.");
            if (!taskIds.Add(task.Id))// если id уже есть в HashSet - ошибка
                throw new InvalidDataException("Two tasks have the same id.");
            if (string.IsNullOrWhiteSpace(task.Title))// нет названия или пустое название - ошибка
                throw new InvalidDataException("One of the tasks has no title.");
            if (task.Title.Length > 200)// если длина названия больше 200 символов - ошибка
                throw new InvalidDataException("A task title is longer than 200 characters.");
            if (task.Description == null)// если описание задачи null - присваиваем пустую строку
                task.Description = "";
            if (task.Description.Length > 10000)// если длина описания больше 10000 символов - ошибка
                throw new InvalidDataException("A task description is longer than 10 000 characters.");
            if (!Enum.IsDefined(typeof(Status), task.Status))// если статус задачи не определен в enum Status - ошибка
                throw new InvalidDataException("A task has an unknown status.");
            if (!Enum.IsDefined(typeof(Priority), task.Priority))// если приоритет задачи не определен в enum Priority - ошибка
                throw new InvalidDataException("A task has an unknown priority.");

            if (string.IsNullOrEmpty(task.ProjectId))// если проект задачи null или пустой - присваиваем null
                task.ProjectId = null;
            else if (!projectIds.Contains(task.ProjectId)) // если проект задачи не найден в списке проектов - ошибка
                throw new InvalidDataException("A task refers to a project that does not exist.");
        }

        return data;
    }

    // ---------- Экспорт и импорт ----------

    public void Export(string path)// метод экспортирует данные в файл json по указанному пути
    {
        File.WriteAllText(path, JsonSerializer.Serialize(Data, JsonOptions));
    }

  
    public void ReplaceAll(AppData newData)// метод заменяет все данные на новые, при этом сохраняет старые данные на случай ошибки при сохранении
    {
        AppData oldData = Data;
        Data = newData;
        try// пытаемся сохранить новые данные в файл
        {
            Save();
        }
        catch// если при сохранении произошла ошибка, возвращаем старые данные и выбрасываем исключение
        {
            Data = oldData;
            throw;
        }
    }

    // ---------- Проекты ----------

    public Project FindProject(string id)//метод - найти проект по id и возвращает его, если найден, иначе возвращает null
    {
        if (string.IsNullOrEmpty(id)) return null;
        return Data.Projects.Find(p => p.Id == id);
    }

    public Project AddProject(string name, string color)// метод - добавляет новый проект с уникальным id и свойствами 
    {
        var project = new Project
        {
            Id = Guid.NewGuid().ToString(),
            Name = name,
            Color = color,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };
        Data.Projects.Add(project);
        Save();
        return project;
    }

    public void UpdateProject(Project project, string name, string color)// метод - изменениие свойств проекта (имя и цвет) и обновление даты изменения
    {
        project.Name = name;
        project.Color = color;
        project.UpdatedAt = DateTime.UtcNow;
        Save();
    }

    //задачи удаляемого проекта НЕ удаляются — они остаются без проекта!!!
    public void DeleteProject(Project project)// метод - удаление пректа из списка проектов
    {
        foreach (TaskItem task in Data.Tasks)
        {
            if (task.ProjectId == project.Id)// если проект задачи совпадает с удаляемым проектом, то присваиваем null и обновляем дату изменения
            {
                task.ProjectId = null;
                task.UpdatedAt = DateTime.UtcNow;
            }
        }
        Data.Projects.Remove(project);
        Save();
    }

    // ---------- Задачи ----------

    public TaskItem FindTask(string id)// метод - найти задачу по id и возвращает её, если найдена, иначе возвращает null
    {
        if (string.IsNullOrEmpty(id)) return null;
        return Data.Tasks.Find(t => t.Id == id);
    }

    
    public List<TaskItem> GetTasks(string projectId, string search) // метод - фильтр и поиск задач по проекту и по названию, возвращает список задач, отсортированных по порядковому номеру
    {
        var result = new List<TaskItem>();// создаем новый список задач, в который будем добавлять найденные задачи
        foreach (TaskItem task in Data.Tasks)// проходим по всем задачам в списке задач
        {
            if (!string.IsNullOrEmpty(projectId) && task.ProjectId != projectId) continue;// если проект задачи не совпадает с указанным проектом, то пропускаем эту задачу
            if (!string.IsNullOrEmpty(search) &&// если строка поиска не пустая и название задачи не содержит строку поиска, то пропускаем эту задачу
                task.Title.IndexOf(search, StringComparison.OrdinalIgnoreCase) < 0) continue;
            result.Add(task);
        }
        result.Sort((a, b) => a.SortOrder.CompareTo(b.SortOrder));
        return result;
    }

  
    public void AddTask(TaskItem task)// метод - добавление новой задачи в список задач (уникальный id, свойства)
    {
        task.Id = Guid.NewGuid().ToString();
        task.Status = Status.ToDo;
        task.CreatedAt = DateTime.UtcNow;
        task.UpdatedAt = DateTime.UtcNow;
        task.SortOrder = NextSortOrder(Status.ToDo);
        Data.Tasks.Add(task);
        Save();
    }

    public void UpdateTask(TaskItem task)// метод - изменение свойств задачи (кроме id, даты создания и порядкового номера) и обновление даты изменения
    {
        task.UpdatedAt = DateTime.UtcNow;
        Save();
    }

    public void DeleteTask(TaskItem task)// метод удаляет задачу из списка задач
    {
        Data.Tasks.Remove(task);
        Save();
    }

   
    public void MoveTask(TaskItem task, Status newStatus, TaskItem beforeTask) // метод перемещает задачу в другую колонку (статус) и перед другой задачей (beforeTask), если beforeTask == null — в конец колонки
    {
        // Собираем текущие задачи целевой колонки (без самой перемещаемой)
        var column = new List<TaskItem>();// создаем новый список задач, в который будем добавлять задачи с новым статусом
        foreach (TaskItem t in Data.Tasks)// проходим по всем задачам в списке задач
        {
            if (t.Status == newStatus && t != task) column.Add(t);// если статус задачи совпадает с новым статусом и задача не является перемещаемой, то добавляем её в список column
        }
        column.Sort((a, b) => a.SortOrder.CompareTo(b.SortOrder));// сортируем список column по порядковому номеру

        // Вставляем на нужное место
        int index = beforeTask == null ? column.Count : column.IndexOf(beforeTask);
        if (index < 0) index = column.Count;// если beforeTask не найден, то вставляем в конец колонки
        column.Insert(index, task);

        task.Status = newStatus;// меняем статус задачи на новый
        task.UpdatedAt = DateTime.UtcNow;

        // Заново нумеруем порядок: 0, 1, 2 ...
        for (int i = 0; i < column.Count; i++)// проходим по всем задачам в списке column
        {
            column[i].SortOrder = i;
        }
        Save();
    }

    private int NextSortOrder(Status status)// метод возвращает следующий порядковый номер для новой задачи в колонке со статусом status
    {
        int max = -1;
        foreach (TaskItem t in Data.Tasks)
        {
            if (t.Status == status && t.SortOrder > max) max = t.SortOrder;
        }
        return max + 1;
    }
}
