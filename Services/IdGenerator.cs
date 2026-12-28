namespace Task_5.Services;

public static class IdGenerator
{
    // Important: the method name is fixed by the task (getUniqIdValue).
    // Note: Guid.NewGuid() returns a random 128-bit identifier; "N" formats it without dashes.
    public static string getUniqIdValue() => Guid.NewGuid().ToString("N");
}