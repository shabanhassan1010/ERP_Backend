using ErpSystem.Domain.Exceptions;

namespace ErpSystem.Application.Common;

// For an edit form. SQL Server gives the row a new RowVersion at every save. The screen gets it with the row and sends it back with the change:
// a different one means that somebody else saved in between, and this save would wipe out their change.
public static class RowVersionCheck
{
    public static void ThrowIfChanged(byte[] current, byte[] fromTheScreen)
    {
        if (!current.SequenceEqual(fromTheScreen))
            throw new ConcurrencyException();
    }
}
