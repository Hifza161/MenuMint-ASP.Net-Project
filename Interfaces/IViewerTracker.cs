namespace MenuMint.Interfaces;

public interface IViewerTracker
{
    /// <summary>Registers a guest connection for a restaurant and returns the new viewer count.</summary>
    int Join(string connectionId, int restaurantId);

    /// <summary>Removes a connection. Returns the restaurant it was watching, or null if it was not tracked.</summary>
    int? Leave(string connectionId);

    int Count(int restaurantId);
}