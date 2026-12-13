namespace Tunix.Connect.Core;

public enum BorrowStartChoice { Online, Ask, TryOffline }

// A user-reported reminder is never proof of a checkout. A remembered preference
// permits only an ordinary vendor launch, not offline license activation.
public static class DailyStartPolicy
{
    public static BorrowStartChoice Choose(BorrowReminder? reminder, DateOnly today,
        LicenseSourceKind sources, bool preferOffline, bool retryOnline = false)
    {
        if (retryOnline) return BorrowStartChoice.Online;
        if (!LicenseSourceEvidence.HasOnlyUniversityEvidence(sources) ||
            reminder?.Evaluate(today) is not (BorrowReminderState.Reported or BorrowReminderState.DueSoon))
            return BorrowStartChoice.Online;
        // The date alone says nothing about expiry time. Ask on the due date.
        return preferOffline && reminder.ReturnDate > today
            ? BorrowStartChoice.TryOffline : BorrowStartChoice.Ask;
    }
}
