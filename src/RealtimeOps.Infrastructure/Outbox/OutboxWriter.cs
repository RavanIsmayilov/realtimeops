using System.Text.Json;
using RealtimeOps.Application.Common.Interfaces;
using RealtimeOps.Domain.Entities;
using RealtimeOps.Infrastructure.Persistence;

namespace RealtimeOps.Infrastructure.Outbox;

public class OutboxWriter : IOutboxWriter
{
    private readonly AppDbContext _db;

    public OutboxWriter(AppDbContext db) => _db = db;

    public void Enqueue(Guid? workspaceId, string type, object payload)
    {
        var json = JsonSerializer.Serialize(payload);
        _db.OutboxMessages.Add(new OutboxMessage(workspaceId, type, json));
    }
}
