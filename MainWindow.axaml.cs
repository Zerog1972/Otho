// Classe de la fenêtre principale du jeu Othello.
// Gère l'interface utilisateur, les interactions joueur et les modes de jeu (2 joueurs, 1 joueur vs IA, auto-play).
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace Otho;

/// <summary>
/// Fenêtre principale de l'application Otho.
/// Contient le plateau de jeu, les contrôles et gère les interactions utilisateur ainsi que les appels à l'IA.
/// </summary>
public partial class MainWindow : Window
{
    /// <summary>Instance du jeu Othello contenant la logique métier.</summary>
    private readonly OthelloGame _game;

    /// <summary>Dictionnaire associant chaque coordonnée (ligne, colonne) à sa cellule graphique (Border).</summary>
    private readonly Dictionary<(int, int), Border> _cells = new();

    /// <summary>Stocke la dernière coordonnée (ligne, colonne) jouée pour la surbrillance.</summary>
    private (int row, int col)? _lastMove;

    /// <summary>Indique si le mode Auto Play est actif.</summary>
    private bool _isAutoPlaying;

    /// <summary>Token d'annulation pour le mode Auto Play.</summary>
    private CancellationTokenSource? _autoPlayCts;

    /// <summary>Indique si on attend que l'IA joue son coup.</summary>
    private bool _waitingForAi;

    /// <summary>
    /// Couleurs de surbrillance utilisées pour les indicateurs de coups valides.
    /// </summary>
    private static readonly SolidColorBrush ValidMoveBrush = new(Color.FromArgb(80, 255, 215, 0));
    private static readonly SolidColorBrush ValidMoveBrushDark = new(Color.FromArgb(40, 255, 215, 0));

    /// <summary>
    /// Pinceau pour les pions Noirs (dégradé radial)
    /// </summary>
    private static readonly RadialGradientBrush BlackGradient = new()
    {
        Center = new RelativePoint(0.35, 0.35, RelativeUnit.Relative),
        GradientStops =
        {
            new GradientStop(Color.FromRgb(0x3A, 0x3A, 0x3A), 0.0),
            new GradientStop(Color.FromRgb(0x1A, 0x1A, 0x1A), 0.5),
            new GradientStop(Color.FromRgb(0x00, 0x00, 0x00), 1.0),
        }
    };

    /// <summary>
    /// Pinceau pour les pions Blancs (dégradé radial)
    /// </summary>
    private static readonly RadialGradientBrush WhiteGradient = new()
    {
        Center = new RelativePoint(0.35, 0.35, RelativeUnit.Relative),
        GradientStops =
        {
            new GradientStop(Color.FromRgb(0xFF, 0xFF, 0xFF), 0.0),
            new GradientStop(Color.FromRgb(0xF0, 0xF0, 0xF0), 0.5),
            new GradientStop(Color.FromRgb(0xD0, 0xD0, 0xD0), 1.0),
        }
    };

    /// <summary>Pinceau de fond de cellule standard.</summary>
    private static readonly SolidColorBrush CellNormalBrush = new(Color.FromRgb(0, 0x88, 0));

    /// <summary>Pinceau de fond de cellule au survol.</summary>
    private static readonly SolidColorBrush CellHoverBrush = new(Color.FromRgb(0x22, 0xAA, 0x22));

    /// <summary>Pinceau de fond de cellule pour le dernier coup.</summary>
    private static readonly SolidColorBrush CellLastMoveBrush = new(Color.FromArgb(80, 255, 107, 53));

    /// <summary>Pinceau pour l'indicateur de coup valide (petite pastille dorée).</summary>
    private static readonly RadialGradientBrush ValidDotBrush = new()
    {
        Center = new RelativePoint(0.5, 0.5, RelativeUnit.Relative),
        GradientStops =
        {
            new GradientStop(Color.FromArgb(200, 255, 215, 0), 0.0),
            new GradientStop(Color.FromArgb(100, 255, 215, 0), 0.6),
            new GradientStop(Color.FromArgb(0, 255, 215, 0), 1.0),
        }
    };

    /// <summary>Pinceau de bordure de cellule.</summary>
    private static readonly SolidColorBrush CellBorderBrush = new(Color.FromRgb(0, 0x44, 0));

    /// <summary>Pinceau de bordure de cellule au survol.</summary>
    private static readonly SolidColorBrush CellBorderHoverBrush = new(Color.FromRgb(0x55, 0xCC, 0x55));

    /// <summary>
    /// Constructeur de la fenêtre principale.
    /// Initialise les composants graphiques, crée une nouvelle partie et met à jour l'affichage.
    /// </summary>
    public MainWindow()
    {
        InitializeComponent();
        _game = new OthelloGame();
        InitializeBoard();
        UpdateUI();
    }

    /// <summary>
    /// Initialise le plateau de jeu graphique en créant une grille 8x8 de cellules.
    /// Chaque cellule est un conteneur Border avec un Ellipse pour représenter les pions.
    /// Les cellules s'étirent uniformément pour remplir l'espace disponible.
    /// </summary>
    private void InitializeBoard()
    {
        BoardContainer.Children.Clear();
        _cells.Clear();

        // Configure la grille pour avoir 8 lignes et 8 colonnes de taille égale (proportionnelle)
        BoardContainer.RowDefinitions.Clear();
        BoardContainer.ColumnDefinitions.Clear();
        for (int i = 0; i < 8; i++)
        {
            BoardContainer.RowDefinitions.Add(new RowDefinition(new GridLength(1, GridUnitType.Star)));
            BoardContainer.ColumnDefinitions.Add(new ColumnDefinition(new GridLength(1, GridUnitType.Star)));
        }

        for (int row = 0; row < 8; row++)
        {
            for (int col = 0; col < 8; col++)
            {
                // Crée la cellule (case du plateau) qui s'étire dans sa cellule de grille
                var cell = new Border
                {
                    Background = CellNormalBrush,
                    BorderBrush = CellBorderBrush,
                    BorderThickness = new Avalonia.Thickness(0.5),
                };

                // Conteneur pour superposer le pion et l'indicateur de coup valide
                var overlayGrid = new Grid();

                // Ellipse qui représentera le pion (Noir ou Blanc) - taille relative
                var ellipse = new Avalonia.Controls.Shapes.Ellipse
                {
                    Margin = new Avalonia.Thickness(4),
                    Fill = Brushes.Transparent,
                    IsVisible = false,
                    HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Stretch,
                    VerticalAlignment = Avalonia.Layout.VerticalAlignment.Stretch,
                };

                // Petite pastille pour indiquer un coup valide (cachée par défaut)
                var validDot = new Avalonia.Controls.Shapes.Ellipse
                {
                    Width = 16,
                    Height = 16,
                    Fill = ValidDotBrush,
                    IsVisible = false,
                    HorizontalAlignment = Avalonia.Layout.HorizontalAlignment.Center,
                    VerticalAlignment = Avalonia.Layout.VerticalAlignment.Center,
                };

                overlayGrid.Children.Add(validDot);
                overlayGrid.Children.Add(ellipse);
                cell.Child = overlayGrid;

                var r = row;
                var c = col;

                // Gestionnaire de clic
                cell.PointerPressed += (s, e) => OnCellClicked(r, c);

                // Gestionnaire de survol (pointer enter/leave)
                cell.PointerEntered += (s, e) => OnCellHover(r, c, true);
                cell.PointerExited += (s, e) => OnCellHover(r, c, false);

                Grid.SetRow(cell, row);
                Grid.SetColumn(cell, col);
                BoardContainer.Children.Add(cell);
                _cells[(row, col)] = cell;
            }
        }
    }

    /// <summary>
    /// Gère l'effet de survol sur une cellule.
    /// </summary>
    private void OnCellHover(int row, int col, bool isEntering)
    {
        if (_isAutoPlaying || _waitingForAi) return;
        if (_game.IsGameOver) return;

        if (_cells.TryGetValue((row, col), out var cell))
        {
            // Ne surligner que les cellules vides
            if (_game.Board[row, col] == Disk.None)
            {
                // Vérifier si c'est un coup valide pour le joueur actuel
                bool isValid = _game.IsValidMove(row, col, _game.CurrentTurn);
                if (isEntering && isValid)
                {
                    cell.Background = CellHoverBrush;
                    cell.BorderBrush = CellBorderHoverBrush;
                }
                else if (!isEntering)
                {
                    // Restaurer l'état normal
                    bool isLast = _lastMove.HasValue && _lastMove.Value.row == row && _lastMove.Value.col == col;
                    cell.Background = isLast ? CellLastMoveBrush : CellNormalBrush;
                    cell.BorderBrush = CellBorderBrush;
                }
            }
        }
    }

    /// <summary>
    /// Vérifie si le mode de jeu actuel est "1 joueur" (contre l'IA).
    /// </summary>
    private bool IsSinglePlayerMode()
    {
        return GameModeCombo.SelectedIndex >= 1;
    }

    /// <summary>
    /// Détermine si c'est actuellement le tour de l'IA dans un mode 1 joueur.
    /// </summary>
    private bool IsAiTurn()
    {
        if (!IsSinglePlayerMode()) return false;

        bool playerIsBlack = GameModeCombo.SelectedIndex == 1;
        Disk humanDisk = playerIsBlack ? Disk.Black : Disk.White;

        return _game.CurrentTurn != humanDisk;
    }

    /// <summary>
    /// Gère le clic sur une case du plateau.
    /// </summary>
    private async void OnCellClicked(int row, int col)
    {
        if (_isAutoPlaying || _waitingForAi) return;
        if (_game.IsGameOver) return;

        if (_game.MakeMove(row, col))
        {
            _lastMove = (row, col);
            UpdateUI();

            if (_game.IsGameOver)
            {
                ShowGameOver();
                return;
            }

            if (IsAiTurn())
            {
                await PlayAiMove();
            }
        }
    }

    /// <summary>
    /// Exécute le coup de l'IA en fonction du moteur sélectionné (Minimax ou Ollama).
    /// </summary>
    private async Task PlayAiMove()
    {
        _waitingForAi = true;
        try
        {
            await Task.Delay(300);

            Tuple<int, int>? move;

            if (AiEngineCombo.SelectedIndex == 0)
            {
                move = await OthelloAI.GetBestMoveAsync(_game, depth: 4);
            }
            else
            {
                move = await OllamaOthelloAI.GetBestMoveAsync(_game);
                if (move == null)
                {
                    move = await OthelloAI.GetBestMoveAsync(_game, depth: 4);
                }
            }

            if (move != null)
            {
                _lastMove = (move.Item1, move.Item2);
                _game.MakeMove(move.Item1, move.Item2);
                UpdateUI();

                if (_game.IsGameOver)
                {
                    ShowGameOver();
                }
                else if (IsAiTurn())
                {
                    await PlayAiMove();
                }
            }
            else if (_game.IsGameOver)
            {
                ShowGameOver();
            }
        }
        finally
        {
            _waitingForAi = false;
        }
    }

    /// <summary>
    /// Affiche les pastilles indicatrices des coups valides sur le plateau.
    /// </summary>
    private void ShowValidMoves()
    {
        if (_game.IsGameOver) return;

        for (int row = 0; row < 8; row++)
        {
            for (int col = 0; col < 8; col++)
            {
                if (_cells.TryGetValue((row, col), out var cell)
                    && cell.Child is Grid overlayGrid
                    && overlayGrid.Children.Count >= 2
                    && overlayGrid.Children[0] is Avalonia.Controls.Shapes.Ellipse dot)
                {
                    bool isValid = _game.IsValidMove(row, col, _game.CurrentTurn);
                    dot.IsVisible = isValid;
                }
            }
        }
    }

    /// <summary>
    /// Met à jour l'affichage du plateau et les informations (score, tour, coups valides, dernier coup).
    /// </summary>
    private void UpdateUI()
    {
        var board = _game.Board;

        for (int row = 0; row < 8; row++)
        {
            for (int col = 0; col < 8; col++)
            {
                if (_cells.TryGetValue((row, col), out var cell)
                    && cell.Child is Grid overlayGrid
                    && overlayGrid.Children.Count >= 2
                    && overlayGrid.Children[1] is Avalonia.Controls.Shapes.Ellipse ellipse
                    && overlayGrid.Children[0] is Avalonia.Controls.Shapes.Ellipse validDot)
                {
                    var piece = board[row, col];

                    // Mise à jour du pion
                    if (piece == Disk.Black)
                    {
                        ellipse.Fill = BlackGradient;
                        ellipse.IsVisible = true;
                    }
                    else if (piece == Disk.White)
                    {
                        ellipse.Fill = WhiteGradient;
                        ellipse.IsVisible = true;
                    }
                    else
                    {
                        ellipse.IsVisible = false;
                    }

                    // Mise à jour du fond de cellule pour le dernier coup
                    bool isLastMove = _lastMove.HasValue && _lastMove.Value.row == row && _lastMove.Value.col == col;
                    cell.Background = isLastMove ? CellLastMoveBrush : (piece == Disk.None ? CellNormalBrush : CellNormalBrush);
                }
            }
        }

        // Afficher les indicateurs de coups valides
        ShowValidMoves();

        // Mise à jour des textes
        var score = _game.GetScore();
        StatusText.Text = _game.IsGameOver
            ? GetGameOverText()
            : $"Turn: {(_game.CurrentTurn == Disk.Black ? "Black" : "White")}";

        ScoreText.Text = $"Black: {score.Black} - White: {score.White}";
    }

    /// <summary>
    /// Retourne le texte de fin de partie en fonction du score.
    /// </summary>
    private string GetGameOverText()
    {
        var score = _game.GetScore();
        if (score.Black > score.White)
            return "Game Over - Black wins!";
        if (score.White > score.Black)
            return "Game Over - White wins!";
        return "Game Over - It's a tie!";
    }

    /// <summary>
    /// Affiche le message de fin de partie.
    /// </summary>
    private void ShowGameOver()
    {
        StatusText.Text = GetGameOverText();
    }

    /// <summary>
    /// Gestionnaire du clic sur le bouton "New Game".
    /// </summary>
    private void ResetButton_Click(object? sender, RoutedEventArgs e)
    {
        _autoPlayCts?.Cancel();
        _isAutoPlaying = false;
        _waitingForAi = false;
        _lastMove = null;
        _game.Initialize();
        UpdateUI();

        if (IsAiTurn())
        {
            _ = PlayAiMove();
        }
    }

    /// <summary>
    /// Gestionnaire du clic sur le bouton "Auto Play".
    /// </summary>
    private async void AutoPlayButton_Click(object? sender, RoutedEventArgs e)
    {
        if (_isAutoPlaying)
        {
            _autoPlayCts?.Cancel();
            _isAutoPlaying = false;
            return;
        }

        _isAutoPlaying = true;
        AutoPlayButton.Content = "Stop";
        _autoPlayCts = new CancellationTokenSource();

        try
        {
            while (!_game.IsGameOver && !_autoPlayCts.Token.IsCancellationRequested)
            {
                var move = await OthelloAI.GetBestMoveAsync(_game, depth: 4);
                if (move != null)
                {
                    _lastMove = (move.Item1, move.Item2);
                    _game.MakeMove(move.Item1, move.Item2);
                    UpdateUI();
                    await Task.Delay(400, _autoPlayCts.Token);
                }
                else
                {
                    break;
                }
            }

            if (_game.IsGameOver)
            {
                ShowGameOver();
            }
        }
        catch (TaskCanceledException)
        {
        }
        finally
        {
            _isAutoPlaying = false;
            AutoPlayButton.Content = "Auto Play";
        }
    }

    /// <summary>
    /// Gestionnaire du clic sur le bouton "Benchmark".
    /// </summary>
    private async void BenchmarkButton_Click(object? sender, RoutedEventArgs e)
    {
        BenchmarkButton.IsEnabled = false;
        StatusText.Text = "Running benchmark...";

        int blackWins = 0, whiteWins = 0, ties = 0;

        for (int i = 0; i < 10; i++)
        {
            var game = new OthelloGame();
            while (!game.IsGameOver)
            {
                var move = await OthelloAI.GetBestMoveAsync(game, depth: 4);
                if (move != null)
                    game.MakeMove(move.Item1, move.Item2);
                else
                    break;
            }

            var score = game.GetScore();
            if (score.Black > score.White) blackWins++;
            else if (score.White > score.Black) whiteWins++;
            else ties++;
        }

        StatusText.Text = $"Benchmark: Black {blackWins} - White {whiteWins} - Ties {ties}";
        BenchmarkButton.IsEnabled = true;
    }

    /// <summary>
    /// Gestionnaire du clic sur le bouton "Train AI".
    /// </summary>
    private async void TrainButton_Click(object? sender, RoutedEventArgs e)
    {
        TrainButton.IsEnabled = false;
        StatusText.Text = "Training AI (100 games)...";

        var trainer = new Trainer();
        var bestWeights = await trainer.RunTraining(100, msg =>
        {
            Avalonia.Threading.Dispatcher.UIThread.Post(() => StatusText.Text = msg);
        });

        OthelloAI.Weights = bestWeights;

        StatusText.Text = "Training complete! Best weights loaded.";
        TrainButton.IsEnabled = true;
    }
}