namespace Task_5.Services;

public sealed class EmailOptions
{
    public string Host { get; set; } = "smtp.gmail.com";

    public int Port { get; set; } = 587;

    public string Address { get; set; } = string.Empty;

    public string FromName { get; set; } = "The App";

    public string AppPassword { get; set; } = string.Empty;

    public string PublicBaseUrl { get; set; } = "http://localhost:5208";
}