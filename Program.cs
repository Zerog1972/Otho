// Point d'entrée de l'application Otho.
// Configure et lance l'application Avalonia avec les paramètres par défaut.
using Avalonia;
using System;

namespace Otho;

/// <summary>
/// Classe principale contenant le point d'entrée de l'application.
/// Utilise le modèle de threading STA (Single-Threaded Apartment) requis par Avalonia.
/// </summary>
class Program
{
    /// <summary>
    /// Point d'entrée de l'application.
    /// Construit et démarre l'application Avalonia en mode desktop classique.
    /// </summary>
    /// <param name="args">Arguments de la ligne de commande.</param>
    [STAThread]
    public static void Main(string[] args) =>
        BuildAvaloniaApp().StartWithClassicDesktopLifetime(args);

    /// <summary>
    /// Configure l'application Avalonia avec les services requis :
    /// détection de la plateforme, polices Inter et journalisation.
    /// </summary>
    public static AppBuilder BuildAvaloniaApp()
        => AppBuilder.Configure<App>()
            .UsePlatformDetect()
            .WithInterFont()
            .LogToTrace();
}