using System.Net;
using Task_5.Models;

namespace Task_5.Services;

public static class EmailTemplates
{
    public static EmailMessage Confirmation(string to, string name, string link)
    {
        var safeName = WebUtility.HtmlEncode(name);
        var safeLink = WebUtility.HtmlEncode(link);

        var html = $"""
            <p>Hi {safeName},</p>
            <p>Please confirm your email address by clicking the button below.</p>
            <p>
                <a href="{safeLink}"
                style="display:inline-block;padding:10px 18px;background:#0d6efd;color:#ffffff;text-decoration:none;border-radius:4px;">
                    Confirm email
                </a>
            </p>
            <p>If the button does not work, copy and paste this link into your browser:</p>
            <p>{safeLink}</p>
            <p>— The App</p>
            """;

        var text = $"""
            Hi {name},

            Please confirm your email address by opening this link:
            {link}

            — The App
            """;

        return new EmailMessage(to, "Confirm your email — The App", html, text);
    }
}