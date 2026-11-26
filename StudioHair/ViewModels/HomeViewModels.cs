using StudioHair.Configuration;
using StudioHair.Models;

namespace StudioHair.ViewModels;

public sealed class HomeViewModel
{
    public IReadOnlyList<Service> PopularServices { get; init; } = [];

    public IReadOnlyList<string> OpeningHours { get; init; } = [];

    public ContactOptions Contact { get; init; } = new();

    public int ActiveServicesCount { get; init; }

    public int CancellationMinHours { get; init; }
}
