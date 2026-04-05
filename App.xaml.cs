using System.Windows;
using System.Windows.Media;
using MaterialDesignColors;
using MaterialDesignThemes.Wpf;

namespace ProverbsDesktop
{
    public partial class App : Application
    {
        public App()
        {
            // Initialize XAML (required)
            InitializeComponent();

            // Create a new theme instance
            var theme = new Theme();

            // Choose primary and secondary colors from the built-in swatches
            Color primaryColor = SwatchHelper.Lookup[MaterialDesignColor.Indigo];
            Color secondaryColor = SwatchHelper.Lookup[MaterialDesignColor.Lime];

            theme.SetPrimaryColor(primaryColor);
            theme.SetSecondaryColor(secondaryColor);

            // Light or dark base theme
            theme.SetLightTheme();
            // If you want dark instead, comment the line above and uncomment this:
            // theme.SetDarkTheme();

            // Apply theme to the application resource dictionary
            this.Resources.SetTheme(theme);
        }
    }
}