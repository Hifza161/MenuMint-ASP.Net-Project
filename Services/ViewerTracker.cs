using System.Collections.Concurrent;
using MenuMint.Interfaces;

namespace MenuMint.Services;

// Singleton: remembers which restaurant each open guest connection is watching.
// In memory, so with several server instances you would use Azure SignalR Service or Redis instead.
public class ViewerTracker : IViewerTracker
{
    private readonly ConcurrentDictionary<string, int> _byConnection = new();

    public int Join(string connectionId, int restaurantId)
    {
        _byConnection[connectionId] = restaurantId;
        return Count(restaurantId);
    }

    public int? Leave(string connectionId) =>
        _byConnection.TryRemove(connectionId, out var restaurantId) ? restaurantId : null;

    public int Count(int restaurantId) => _byConnection.Values.Count(id => id == restaurantId);
}