using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices.WindowsRuntime;
using System.Threading.Tasks;
using Microsoft.UI;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using Microsoft.UI.Xaml.Data;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Navigation;
using Microsoft.UI.Xaml.Shapes;
using Windows.Foundation;
using Windows.Foundation.Collections;
using System.Text;
using Windows.Storage.Pickers;
using WinRT.Interop;

// Pour en savoir plus sur WinUI, la structure du projet WinUI,
// et plus sur nos mod�les de projet, voir : http://aka.ms/winui-project-info.

namespace Otho
{
    /// <summary>
    /// Une fen�tre vide qui peut �tre utilis�e seule ou navig�e � l'int�rieur d'un Frame.
    /// Contient l'interface utilisateur principale du jeu Othello.
    /// </summary>
        public sealed partial class MainWindow : Window
    {
        private OthelloGame game;
        private Button[,] buttons = null!;
        private bool isAutoPlaying = false;
        
        // Nouveaux drapeaux pour le mode Joueur vs IA (PvE)
        private bool isVsComputer = false;
        private Disk computerColor = Disk.None;
        private bool isAiThinking = false;
        private bool useOllamaAi = false;

        public MainWindow()
        {
            this.InitializeComponent();
            game = new OthelloGame();
            CreateBoard();
            
            // Initialise le mode de jeu bas? sur la s?lection par d?faut du combo (2 Joueurs)
            GameModeCombo.SelectionChanged += (s, e) => ResetButton_Click(null, null);
            AiEngineCombo.SelectionChanged += (s, e) => ResetButton_Click(null, null);
            UpdateBoard();
        }

        /// <summary>
        /// Cr�e dynamiquement la grille de boutons 8x8 pour le plateau.
        /// </summary>
        private void CreateBoard()
        {
            buttons = new Button[8, 8];
            BoardContainer.Children.Clear();
            BoardContainer.RowDefinitions.Clear();
            BoardContainer.ColumnDefinitions.Clear();

            // Create 9x9 grid (1 header row/col + 8 game rows/cols)
            for (int i = 0; i < 9; i++)
            {
                // Header row/col gets fixed smaller size (e.g. 30px), others get Star sizing
                if (i == 0)
                {
                    BoardContainer.RowDefinitions.Add(new RowDefinition { Height = new GridLength(30) });
                    BoardContainer.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(30) });
                }
                else
                {
                    BoardContainer.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
                    BoardContainer.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                }
            }

            for (int r = 0; r < 9; r++)
            {
                for (int c = 0; c < 9; c++)
                {
                    if (r == 0 && c == 0)
                    {
                        // Top-left corner: Empty
                        continue;
                    }
                    else if (r == 0)
                    {
                        // Column Headers (A-H)
                        // 'A' is ascii 65. c starts at 1 for 'A'.
                        char label = (char)('A' + (c - 1));
                        var txt = new TextBlock
                        {
                            Text = label.ToString(),
                            HorizontalAlignment = HorizontalAlignment.Center,
                            VerticalAlignment = VerticalAlignment.Center,
                            FontWeight = Microsoft.UI.Text.FontWeights.Bold,
                            Foreground = new SolidColorBrush(Colors.White)
                        };
                        Grid.SetRow(txt, r);
                        Grid.SetColumn(txt, c);
                        BoardContainer.Children.Add(txt);
                    }
                    else if (c == 0)
                    {
                        // Row Headers (1-8)
                        var txt = new TextBlock
                        {
                            Text = r.ToString(), // r is 1..8 directly
                            HorizontalAlignment = HorizontalAlignment.Center,
                            VerticalAlignment = VerticalAlignment.Center,
                            FontWeight = Microsoft.UI.Text.FontWeights.Bold,
                            Foreground = new SolidColorBrush(Colors.White)
                        };
                        Grid.SetRow(txt, r);
                        Grid.SetColumn(txt, c);
                        BoardContainer.Children.Add(txt);
                    }
                    else
                    {
                        // Game Board Buttons (offset by 1)
                        int gameR = r - 1;
                        int gameC = c - 1;

                        var btn = new Button();
                        btn.HorizontalAlignment = HorizontalAlignment.Stretch;
                        btn.VerticalAlignment = VerticalAlignment.Stretch;
                        btn.Margin = new Thickness(1);
                        btn.Tag = new Tuple<int, int>(gameR, gameC);
                        btn.Padding = new Thickness(0); // Supprime le padding pour �viter de tronquer les pions
                        btn.HorizontalContentAlignment = HorizontalAlignment.Center;
                        btn.VerticalContentAlignment = VerticalAlignment.Center;
                        btn.Click += Cell_Click;
                        
                        // Ajustements de style pour rendre l'interface plus propre
                        // Note : Les styles des boutons WinUI sont complexes, surcharger le background fonctionne 
                        // mais les �tats de survol restent par d�faut.
                        btn.Background = new SolidColorBrush(Colors.Transparent); 
                        
                        // Add border for grid lines visual
                        // Actually margins handled it before. 
                        
                        Grid.SetRow(btn, r);
                        Grid.SetColumn(btn, c);
                        BoardContainer.Children.Add(btn);
                        buttons[gameR, gameC] = btn;
                    }
                }
            }
        }

        /// <summary>
        /// G�re le clic sur une case du plateau.
        /// </summary>
        private async void Cell_Click(object sender, RoutedEventArgs e)
        {
            if (isAutoPlaying || isAiThinking) return;

            if (sender is Button btn && btn.Tag is Tuple<int, int> pos)
            {
                // V�rifie si c'est au tour de l'humain en mode PvE
                if (isVsComputer && game.CurrentTurn == computerColor) return;

                if (game.MakeMove(pos.Item1, pos.Item2))
                {
                    UpdateBoard();

                    // Si PvE, d�clenche l'IA
                    if (isVsComputer && !game.IsGameOver)
                    {
                        await RunAiSequence();
                    }
                }
            }
        }

        /// <summary>
        /// S�quence de jeu de l'IA (g�re potentiellement plusieurs tours si l'humain passe).
        /// </summary>
        private async Task RunAiSequence()
        {
             while (isVsComputer && !game.IsGameOver && game.CurrentTurn == computerColor)
             {
                 isAiThinking = true;
                 
                 // Affiche "Thinking..." dans le statut
                 StatusText.Text = $"Turn: {game.CurrentTurn} (Thinking...)";
                 
                 await PlayAiTurn();
                 UpdateBoard();
                 
                 isAiThinking = false;
                 
                 // Petit d�lai pour rendre le jeu plus naturel
                 await Task.Delay(300);
             }

             // Une fois la s�quence IA termin�e (c'est au tour de l'humain ou fin de partie),
             // on met � jour le plateau une derni�re fois pour afficher les aides (points gris)
             // maintenant que isAiThinking est faux.
             UpdateBoard();
        }

        private async void ResetButton_Click(object? sender, RoutedEventArgs? e)
        {
            isAutoPlaying = false;
            isAiThinking = false;
            game.Initialize();
            useOllamaAi = AiEngineCombo.SelectedIndex == 1;
            
            // Configure le mode de jeu
            int mode = GameModeCombo.SelectedIndex;
            if (mode == 0) // 2 Joueurs
            {
                isVsComputer = false;
                computerColor = Disk.None;
            }
            else if (mode == 1) // 1 Joueur (Noir) -> CPU est Blanc
            {
                isVsComputer = true;
                computerColor = Disk.White;
            }
            else if (mode == 2) // 1 Joueur (Blanc) -> CPU est Noir
            {
                isVsComputer = true;
                computerColor = Disk.Black;
            }

            UpdateBoard();
            
            // Si CPU est Noir, il commence
            if (isVsComputer && computerColor == Disk.Black)
            {
                await RunAiSequence();
            }
        }

        private async void AutoPlayButton_Click(object sender, RoutedEventArgs e)
        {
            if (isAutoPlaying) return;
            isAutoPlaying = true;
            
            // Permet de red�marrer si le jeu est d�j� fini
            if (game.IsGameOver)
            {
                game.Initialize();
                UpdateBoard();
                await Task.Delay(500);
            }

            while (isAutoPlaying && !game.IsGameOver)
            {
                await PlayAiTurn();
                UpdateBoard();
                await Task.Delay(500); // Wait 500ms between moves
            }
            
            isAutoPlaying = false;
        }

        private async void BenchmarkButton_Click(object sender, RoutedEventArgs e)
        {
            if (isAutoPlaying) return;
            isAutoPlaying = true;
            BenchmarkButton.IsEnabled = false; // D�sactive le bouton pendant l'ex�cution

            int blackWins = 0;
            int whiteWins = 0;
            int draws = 0;
            int totalGames = 10;

            for (int i = 0; i < totalGames; i++)
            {
                StatusText.Text = $"Benchmark: Game {i + 1}/{totalGames} running...";
                
                // Initialise une nouvelle partie
                game.Initialize();
                UpdateBoard(); // Affiche l'�tat de d�part
                await Task.Yield(); // Rend la main � l'UI pour afficher le texte

                // Joue jusqu'� la fin
                while (!game.IsGameOver)
                {
                    // Pas de d�lai artificiel pour vitesse maximale
                    var bestMove = await OthelloAI.GetBestMoveAsync(game, 4);
                    if (bestMove != null)
                    {
                        game.MakeMove(bestMove.Item1, bestMove.Item2);
                    }
                    else
                    {
                         // Gestion du cas de blocage
                         if (!game.HasValidMoves(game.CurrentTurn))
                         {
                             // Si bloqu�, on sort pour �viter la boucle infinie
                             break; 
                         }
                    }
                }

                // Fin de partie
                var scores = game.GetScore();
                if (scores.Black > scores.White) blackWins++;
                else if (scores.White > scores.Black) whiteWins++;
                else draws++;
                
                // Mise � jour rapide du plateau � la fin
                UpdateBoard();
                await Task.Delay(100); 
            }

            StatusText.Text = $"Benchmark Finished: Black: {blackWins} - White: {whiteWins} - Draws: {draws}";
            BenchmarkButton.IsEnabled = true;
            isAutoPlaying = false;
        }

        private async void TrainButton_Click(object sender, RoutedEventArgs e)
        {
            if (isAutoPlaying) return;
            isAutoPlaying = true;
            TrainButton.IsEnabled = false;

            var trainer = new Trainer();
            int totalGames = 1000; // Augment� � 1000 parties

            StatusText.Text = "Starting Training (1000 games)...";
            
            var betterWeights = await Task.Run(async () => {
                return await trainer.RunTraining(totalGames, (msg) => {
                     // Renvoie vers le thread UI pour les mises � jour
                     this.DispatcherQueue.TryEnqueue(() => {
                         StatusText.Text = msg;
                     });
                });
            });

            // Met � jour les poids globaux
            OthelloAI.Weights = betterWeights;
            
            // Formatte les poids en code C# et sauvegarde
            string weightsCode = FormatWeightsAsCode(betterWeights);
            try 
            {
                string path = System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "OthelloBestWeights.txt");
                await File.WriteAllTextAsync(path, weightsCode);
                StatusText.Text = $"Training Complete! Weights saved to: {path}";
            }
            catch (Exception ex)
            {
                StatusText.Text = "Training Complete, but failed to save file: " + ex.Message;
            }

            TrainButton.IsEnabled = true;
            isAutoPlaying = false;
        }

        private string FormatWeightsAsCode(int[,] weights)
        {
            StringBuilder sb = new StringBuilder();
            sb.AppendLine("public static int[,] Weights = {");
            for (int r = 0; r < 8; r++)
            {
                sb.Append("    { ");
                for (int c = 0; c < 8; c++)
                {
                    sb.Append($"{weights[r, c],3}");
                    if (c < 7) sb.Append(", ");
                }
                sb.Append(" }");
                if (r < 7) sb.Append(",");
                sb.AppendLine();
            }
            sb.AppendLine("};");
            return sb.ToString();
        }

        private async Task PlayAiTurn()
        {
            Tuple<int, int>? bestMove = null;

            if (useOllamaAi)
            {
                bestMove = await OllamaOthelloAI.GetBestMoveAsync(game);
            }

            if (bestMove == null)
            {
                // Fallback local Minimax si Ollama indisponible ou r?ponse invalide
                bestMove = await OthelloAI.GetBestMoveAsync(game, 4);
            }

            if (bestMove != null)
            {
                game.MakeMove(bestMove.Item1, bestMove.Item2);
            }
            // Si bestMove est null, pas de coup disponible (pass ou fin g?r? par la logique de boucle)
            
            // Ajoute un petit d?lai
            await Task.Delay(100); 
        }

        private void UpdateBoard()
        {
            // Determine if we should show valid moves
            // Show hints only if game is active, not auto-playing, and it is a human's turn
            bool showHints = !game.IsGameOver && !isAutoPlaying && !isAiThinking;
            
            if (isVsComputer && game.CurrentTurn == computerColor)
            {
                showHints = false;
            }

            for (int r = 0; r < 8; r++)
            {
                for (int c = 0; c < 8; c++)
                {
                    var disk = game.Board[r, c];
                    var btn = buttons[r, c];
                    
                    if (disk == Disk.None)
                    {
                        if (showHints && game.IsValidMove(r, c, game.CurrentTurn))
                        {
                            var dot = new Ellipse();
                            dot.Width = 12;
                            dot.Height = 12;
                            // Use semi-transparent gray/accent color for visibility
                            dot.Fill = new SolidColorBrush(Microsoft.UI.Colors.LightSlateGray);
                            dot.Opacity = 0.6;
                            
                            // Optional: indicate capture potential? Keep it simple for now.
                            btn.Content = dot;
                        }
                        else
                        {
                           btn.Content = null;
                        }
                    }
                    else
                    {
                        var ellipse = new Ellipse();
                        ellipse.Width = 36; // Taille augment�e l�g�rement, rentre dans 50x50 sans padding
                        ellipse.Height = 36;
                        ellipse.Fill = new SolidColorBrush(disk == Disk.Black ? Colors.Black : Colors.White);
                        
                        // Ajoute un contour pour le contraste
                        ellipse.Stroke = new SolidColorBrush(Colors.Gray);
                        ellipse.StrokeThickness = 2;
                        
                        btn.Content = ellipse;
                    }
                }
            }

            var scores = game.GetScore();
            ScoreText.Text = $"Black: {scores.Black} - White: {scores.White}";

            if (game.IsGameOver)
            {
                // D�termine le vainqueur
                string result;
                if (scores.Black > scores.White) result = "Black Wins!";
                else if (scores.White > scores.Black) result = "White Wins!";
                else result = "Draw!";
                
                StatusText.Text = "Game Over - " + result;
            }
            else
            {
                StatusText.Text = $"Turn: {game.CurrentTurn}";
            }
        }
    }
}
