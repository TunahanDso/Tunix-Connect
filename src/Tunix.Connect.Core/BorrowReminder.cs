namespace Tunix.Connect.Core;

// Reminder only: never grants, verifies, extends or returns an actual license.
public enum BorrowReminderState { None, Reported, DueSoon, Expired, Invalid }
public sealed record BorrowReminder(DateOnly ReturnDate, DateOnly RecordedOn)
{
    public static BorrowReminder Create(DateOnly returnDate, DateOnly today)
    {
        if (returnDate < today || returnDate.DayNumber - today.DayNumber > 30)
            throw new ArgumentOutOfRangeException(nameof(returnDate));
        return new(returnDate, today);
    }
    public BorrowReminderState Evaluate(DateOnly today)
    {
        if (ReturnDate < RecordedOn || ReturnDate.DayNumber - RecordedOn.DayNumber > 30 || today < RecordedOn)
            return BorrowReminderState.Invalid;
        if (today > ReturnDate) return BorrowReminderState.Expired;
        return ReturnDate.DayNumber - today.DayNumber <= 2 ? BorrowReminderState.DueSoon : BorrowReminderState.Reported;
    }
}
