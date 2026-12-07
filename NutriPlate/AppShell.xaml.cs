namespace NutriPlate;

public partial class AppShell : Shell
{
	public AppShell()
	{
		InitializeComponent();
		Routing.RegisterRoute("auth", typeof(AuthPage));
		Routing.RegisterRoute("food-details", typeof(FoodDetailsPage));
	}
}
