using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MauiMigrationDemo.Services;

namespace MauiMigrationDemo.ViewModels;

public partial class ItemsViewModel : ObservableObject
{
    private readonly IApiClient _api;

    public ItemsViewModel() : this(new ApiClient()) { }

    public ItemsViewModel(IApiClient api)
    {
        _api = api;
        Items = new ObservableCollection<Item>();
        _ = LoadItemsAsync();
    }

    [ObservableProperty]
    private bool isBusy;

    [ObservableProperty]
    private ObservableCollection<Item> items = new();

    [RelayCommand]
    private async Task LoadItemsAsync()
    {
        if (IsBusy) return;

        IsBusy = true;
        try
        {
            var fetched = await _api.GetItemsAsync();
            Items.Clear();
            foreach (var item in fetched)
                Items.Add(item);
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private async Task ItemTappedAsync(Item item)
    {
        if (item is null) return;

        // MAUI Shell parameter passing
        await Shell.Current.GoToAsync($"detail?id={item.Id}");
    }
}
