namespace Task_5.Services;

public static class IdGenerator
{
    public static string getUniqIdValue() => Guid.NewGuid().ToString("N");
}