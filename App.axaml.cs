// Point d'entrée de l'application Avalonia.
// Configure le chargement du fichier XAML principal et définit la fenêtre principale.
using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;

namespace Otho;

/// <summary>
/// Classe principale de l'application Otho.
/// Gère l'initialisation du thème et l'affichage de la fenêtre principale.
/// </summary>
public partial class App : Application
{
    /// <summary>
    /// Charge le fichier XAML de l'application (App.axaml) qui définit les styles globaux.
    /// </summary>
    public override void Initialize()
    {
        AvaloniaXamlLoader.Load(this);
    }

    /// <summary>
    /// Appelé une fois l'initialisation du framework terminée.
    /// Associe la fenêtre principale (MainWindow) à l'application.
    /// </summary>
    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            desktop.MainWindow = new MainWindow();
        }
        base.OnFrameworkInitializationCompleted();
    }
}