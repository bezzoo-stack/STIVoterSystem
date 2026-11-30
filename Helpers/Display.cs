namespace STI_VoterSystem.Helpers;

public static class Display
{
    /// <summary>Human readable election status: OPEN, SCHEDULED, or CLOSED.</summary>
    public static string ElectionStatus(Models.ElectionSetting? election, DateTime now)
    {
        if (election == null) return "CLOSED";
        if (election.IsArchived) return "ARCHIVED";
        if (!election.IsActive) return "CLOSED";
        if (now < election.StartDate) return "SCHEDULED";

        return election.IsOpen(now) ? "OPEN" : "CLOSED";
    }
}