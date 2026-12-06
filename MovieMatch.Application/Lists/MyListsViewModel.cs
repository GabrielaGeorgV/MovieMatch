namespace MovieMatch.Application.Lists;

public sealed record MyListsViewModel(
    IReadOnlyList<ListItemViewModel> WantToWatch,
    IReadOnlyList<ListItemViewModel> Watched);
