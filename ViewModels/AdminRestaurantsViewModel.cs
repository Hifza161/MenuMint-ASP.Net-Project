namespace MenuMint.ViewModels;

/// <summary>What the admin searched for last. Stored in the session.</summary>
public class AdminListState
{
    public string Search { get; set; } = "";
    public string Status { get; set; } = "all";     // "all", "1" (active) or "0" (deactivated)
}

public class AdminRestaurantsViewModel
{
    public List<AdminRowVm> Rows { get; set; } = new();
    public string Search { get; set; } = "";
    public string Status { get; set; } = "all";

    // Totals for the filter chips (always the whole platform, not just the filtered rows)
    public int Total { get; set; }
    public int Active { get; set; }
    public int Inactive { get; set; }
}