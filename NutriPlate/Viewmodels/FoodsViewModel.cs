using System.Collections.ObjectModel;
using NutriPlate.Models;

namespace NutriPlate.ViewModels;

public class FoodsViewModel : BindableObject
{
    private readonly Supabase.Client supabase;
    private bool isLoading;
    private string errorMessage = string.Empty;

    public ObservableCollection<Food> Foods { get; } = new();

    public bool IsLoading
    {
        get => isLoading;
        private set
        {
            isLoading = value;
            OnPropertyChanged();
        }
    }

    public string ErrorMessage
    {
        get => errorMessage;
        private set
        {
            errorMessage = value;
            OnPropertyChanged();
        }
    }

    public FoodsViewModel(Supabase.Client supabase)
    {
        this.supabase = supabase;
    }

    public async Task LoadFoodsAsync()
    {
        if (IsLoading)
            return;

        IsLoading = true;
        ErrorMessage = string.Empty;

        try
        {
            var response = await supabase.From<Food>().Get();

            Foods.Clear();
            foreach (var food in response.Models)
                Foods.Add(food);
        }
        catch (Exception)
        {
            ErrorMessage = "Could not load foods. Check your connection and try again.";
        }
        finally
        {
            IsLoading = false;
        }
    }
}
