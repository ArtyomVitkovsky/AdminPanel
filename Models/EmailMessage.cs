namespace Task_5.Models;

public sealed record EmailMessage(string To, string Subject, string HtmlBody, string TextBody);