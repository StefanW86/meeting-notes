namespace MeetingAssist.Core.Model;

public enum ProcessingError
{
    Network,
    RateLimit,
    Server,
    InvalidKey,
    Quota,
    BadRequest,
    MissingKey,
    Unknown,
}
