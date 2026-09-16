namespace RealtimeOps.Application.Common.Interfaces;

public interface IOutboxWriter
{
    void Enqueue(Guid? workspaceId, string type, object payload);
}

public static class OutboxMessageTypes
{
    public const string RealtimeEvent = "realtime-event";
    public const string EmailDelivery = "email-delivery";
    public const string EscalationEvent = "escalation-event";
}
