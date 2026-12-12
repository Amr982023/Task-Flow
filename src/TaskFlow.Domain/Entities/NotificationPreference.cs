using TaskFlow.Domain.Enums;

namespace TaskFlow.Domain.Entities;

/// <summary>Per-user switch for each notification type and channel. Missing row means both channels are enabled.</summary>
public class NotificationPreference : Common.BaseEntity
{
    private NotificationPreference() { }

    public int UserId { get; private set; }
    public NotificationType NotificationType { get; private set; }
    public bool InAppEnabled { get; private set; }
    public bool EmailEnabled { get; private set; }

    public static NotificationPreference Create(int userId, NotificationType type, bool inAppEnabled, bool emailEnabled)
        => new()
        {
            UserId = userId,
            NotificationType = type,
            InAppEnabled = inAppEnabled,
            EmailEnabled = emailEnabled
        };

    public void Update(bool inAppEnabled, bool emailEnabled)
    {
        InAppEnabled = inAppEnabled;
        EmailEnabled = emailEnabled;
    }
}
