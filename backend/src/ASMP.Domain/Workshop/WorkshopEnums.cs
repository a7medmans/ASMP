namespace ASMP.Domain.Workshop;

public enum BayType : byte
{
    General = 1,
    QuickLube = 2,
    Body = 3,
    Diagnostic = 4,
}

public enum VisitStatus : byte
{
    CheckedIn = 1,
    InProgress = 2,
    AwaitingApproval = 3,
    Completed = 4,
    Cancelled = 5,
}

public enum ServiceOrderStatus : byte
{
    Draft = 1,
    Scheduled = 2,
    InProgress = 3,
    AwaitingParts = 4,
    AwaitingApproval = 5,
    QualityCheck = 6,
    Completed = 7,
    Invoiced = 8,
    Cancelled = 9,
}

public enum ServiceOrderPriority : byte
{
    Urgent = 1,
    Normal = 2,
    Low = 3,
}

public enum ServiceOrderLineType : byte
{
    Labor = 1,
    Part = 2,
}

public enum ServiceOrderLineStatus : byte
{
    Pending = 1,
    InProgress = 2,
    Done = 3,
}

public enum InspectionResultStatus : byte
{
    Ok = 1,
    Attention = 2,
    Critical = 3,
    NotApplicable = 4,
}
