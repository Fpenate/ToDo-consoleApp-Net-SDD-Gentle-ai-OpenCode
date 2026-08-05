using System.Text.Json.Serialization;

namespace TodoApp.Models;

public sealed record TodoItem(Guid Id, string Title, DateTimeOffset CreatedAt, DateTimeOffset? CompletedAt)
{
    [JsonIgnore] public bool IsCompleted => CompletedAt is not null;
}
