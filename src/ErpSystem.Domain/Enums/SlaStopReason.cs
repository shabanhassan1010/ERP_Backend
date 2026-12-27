namespace ErpSystem.Domain.Enums;

// Why the SLA clock stopped.
public enum SlaStopReason : byte
{
    Resolved = 1,
    Cancelled = 2
}
