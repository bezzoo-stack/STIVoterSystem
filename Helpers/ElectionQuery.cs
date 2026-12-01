using Microsoft.EntityFrameworkCore;
using STI_VoterSystem.Data;
using STI_VoterSystem.Models;

namespace STI_VoterSystem.Helpers;

public static class ElectionQuery
{
    /// <summary>
    /// The election to display across the application: the active (non-archived)
    /// election if one exists, otherwise the most recent non-archived election,
    /// and finally the most recent archived election so historic results remain
    /// viewable.
    /// </summary>
    public static async Task<ElectionSetting?> GetCurrentElectionAsync(this ApplicationDbContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        var current = await context.ElectionSettings
            .Where(e => !e.IsArchived)
            .OrderByDescending(e => e.IsActive)
            .ThenByDescending(e => e.ElectionId)
            .FirstOrDefaultAsync();

        if (current != null)
            return current;

        return await context.ElectionSettings
            .OrderByDescending(e => e.ElectionId)
            .FirstOrDefaultAsync();
    }

    /// <summary>
    /// The election that may currently accept votes: active and not archived.
    /// Whether the voting window is open is decided by <see cref="ElectionSetting.IsOpen"/>.
    /// </summary>
    public static Task<ElectionSetting?> GetVotingElectionAsync(this ApplicationDbContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        return context.ElectionSettings
            .Where(e => e.IsActive && !e.IsArchived)
            .OrderByDescending(e => e.ElectionId)
            .FirstOrDefaultAsync();
    }
}
