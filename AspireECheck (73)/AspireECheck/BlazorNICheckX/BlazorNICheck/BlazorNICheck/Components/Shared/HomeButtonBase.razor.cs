using Microsoft.AspNetCore.Components;

public abstract class HomeButtonBase : ComponentBase
{
    // Inject the NavigationManager here so it's available in all inheriting pages.
    [Inject]
    protected NavigationManager NavManager { get; set; }

    /// <summary>
    /// Navigates the user back to the main Navigator/Menu page.
    /// </summary>
    protected void GoHome()
    {
        // Use the exact route for your Navigator component.
        NavManager.NavigateTo("/navigator");
    }
}