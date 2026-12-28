namespace Task_5.Models;

public class UsersIndexViewModel
{
    public List<UserRowViewModel> Users { get; set; } = new();

    public string Sort { get; set; } = "lastseen";

    public string Dir { get; set; } = "desc";

    public string NextDir(string column)
    {
        return Sort == column && Dir == "asc" ? "desc" : "asc";
    }

    public string SortArrow(string column)
    {
        if (Sort != column)
        {
            return "";
        }

        return Dir == "asc" ? "bi-arrow-up" : "bi-arrow-down";
    }
}

public class UserRowViewModel
{
    public Guid Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public string Email { get; set; } = string.Empty;

    public UserStatus Status { get; set; }

    public DateTime? LastSeenAt { get; set; }
}