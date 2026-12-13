namespace Tunix.Connect.Core;

// UI-thread owned. Each outage produces at most one warning and one recovery notice.
public enum NetworkNotice { None, Outage, Restored }
public sealed class NoticePolicy
{
    private bool outageNotified;
    private DateOnly? borrowDate, lastNoticeDay;
    private BorrowReminderState lastBorrowState;

    public NetworkNotice ObserveNetwork(bool ready, bool warning)
    {
        if (ready)
        {
            if (!outageNotified) return NetworkNotice.None;
            outageNotified = false;
            return NetworkNotice.Restored;
        }
        if (!warning || outageNotified) return NetworkNotice.None;
        outageNotified = true;
        return NetworkNotice.Outage;
    }

    public bool ShouldNotifyBorrow(BorrowReminder? reminder, DateOnly today)
    {
        var state = reminder?.Evaluate(today) ?? BorrowReminderState.None;
        if (state is not (BorrowReminderState.DueSoon or BorrowReminderState.Expired))
        {
            borrowDate = null; lastNoticeDay = null; lastBorrowState = state;
            return false;
        }
        if (borrowDate == reminder!.ReturnDate && lastNoticeDay == today && lastBorrowState == state)
            return false;
        borrowDate = reminder.ReturnDate;
        lastNoticeDay = today;
        lastBorrowState = state;
        return true;
    }
}
