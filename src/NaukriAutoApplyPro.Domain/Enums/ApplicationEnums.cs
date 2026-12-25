namespace NaukriAutoApplyPro.Domain.Enums;

public enum ApplicationStatus
{
    Discovered = 0,
    Matched = 1,
    PendingApproval = 2,
    Applying = 3,
    Applied = 4,
    Skipped = 5,
    Duplicate = 6,
    Failed = 7,
    RequiresManualAction = 8
}

public enum ApplicationMode
{
    SemiAutomatic = 0,
    Automatic = 1
}

public enum WorkMode
{
    Any = 0,
    Remote = 1,
    Hybrid = 2,
    Office = 3
}

public enum LogLevelType
{
    Verbose,
    Debug,
    Information,
    Warning,
    Error,
    Fatal
}

public enum BrowserStatus
{
    Disconnected,
    Connecting,
    Connected,
    RequiresLogin,
    Error
}

