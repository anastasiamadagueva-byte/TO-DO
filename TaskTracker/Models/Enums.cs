namespace TaskTracker.Models;

public enum Status //метод для выбора статуса
{
    ToDo,
    InProgress,
    Done
}


public enum Priority//метод для выбора приоритета
{
    Low,
    Medium,
    High,
    Critical
}

public static class EnumTexts//класс для преобразования статуса и приоритета в текстовое представление
{
    public static string ToText(this Status status)//этот метод расширяет тип status - TO DO, IN PROGRESS, DONE
    {
        switch (status)
        {
            case Status.ToDo: return "TO DO";
            case Status.InProgress: return "IN PROGRESS";
            default: return "DONE";
        }
    }

    public static string ToText(this Priority priority)//этот метод расширяет тип priority - LOW, MEDIUM, HIGH, CRITICAL
    {
        return priority.ToString().ToUpper(); //выписывает приоритет в верхнем регистре
    }
}
