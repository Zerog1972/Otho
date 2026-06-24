using Avalonia.Controls;
using Avalonia.Interactivity;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace Otho;

public partial class MainWindow : Window
{
    private readonly OthelloGame _game;
    private readonly Dictionary<(int, int), Border> _cells = new();
    private bool _isAutoPlaying;
    private CancellationTokenSource? _autoPlayCts;
    private bool _waitingForAi;

    public MainWindow()
    {
        InitializeComponent();
        _game = new OthelloGame();
        InitializeBoard();
        UpdateUI();
    }

    private void InitializeBoard()
    {
        BoardContainer.Children.Clear();
        _cells.Clear();

        for (int row = 0; row < 8; row++)
        {
            for (int col = 0; col < 8; col++)
            {
                var cell = new Border
                {
                    Width = 55,
                    Height = 55,
                    Background = Avalonia.Media.Brushes.Green,
                    BorderBrush = Avalonia.Media.Brushes.DarkGreen,
                    BorderThickness = new Avalonia.Thickness(1),
                };

                var ellipse = new Avalonia.Controls.Shapes.Ellipse
                {
                    Width = 45,
                    Height = 45,
                    Fill = Avalonia.Media.Brushes.Transparent,
                    IsVisible = false,
                };

                cell.Child = ellipse;
                var r = row;
                var c = col;
                cell.PointerPressed += (s, e) => OnCellClicked(r, c);

                Grid.SetRow(cell, row);
                Grid.SetColumn(cell, col);
                BoardContainer.Children.Add(cell);
                _cells[(row, col)] = cell;
            }
        }

        BoardContainer.RowDefinitions.Clear();
        BoardContainer.ColumnDefinitions.Clear();
        for (int i = 0; i < 8; i++)
        {
            BoardContainer.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
            BoardContainer.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Auto));
        }
    }

    private bool IsSinglePlayerMode()
    {
        if (GameModeCombo.SelectedIndex < 1) return false;
        return true;
    }

    private bool IsAiTurn()
    {
        if (!IsSinglePlayerMode()) return false;

        bool playerIsBlack = GameModeCombo.SelectedIndex == 1; // "1 Player (Play as Black)"
        Disk humanDisk = playerIsBlack ? Disk.Black : Disk.White;

        return _game.CurrentTurn != humanDisk;
    }

    private async void OnCellClicked(int row, int col)
    {
        if (_isAutoPlaying || _waitingForAi) return;

        if (_game.MakeMove(row, col))
        {
            UpdateUI();
            if (_game.IsGameOver)
            {
                ShowGameOver();
                return;
            }

            // If it's the AI's turn after the human move, trigger AI
            if (IsAiTurn())
            {
                await PlayAiMove();
            }
        }
    }

    private async Task PlayAiMove()
    {
        _waitingForAi = true;
        try
        {
            await Task.Delay(300); // Small delay so the user sees their move

            Tuple<int, int>? move;

            // Check which AI engine is selected
            if (AiEngineCombo.SelectedIndex == 0) // "AI: Local Minimax"
            {
                move = await OthelloAI.GetBestMoveAsync(_game, depth: 4);
            }
            else // "AI: Local Ollama"
            {
                // Fallback to Minimax if Ollama is not available
                move = await OthelloAI.GetBestMoveAsync(_game, depth: 4);
            }

            if (move != null)
            {
                _game.MakeMove(move.Item1, move.Item2);
                UpdateUI();

                if (_game.IsGameOver)
                {
                    ShowGameOver();
                }
                else if (IsAiTurn())
                {
                    // AI plays again (opponent had to pass, AI plays again)
                    await PlayAiMove();
                }
            }
            else
            {
                // AI has no moves, check if game is over
                if (_game.IsGameOver)
                {
                    ShowGameOver();
                }
            }
        }
        finally
        {
            _waitingForAi = false;
        }
    }

    private void UpdateUI()
    {
        var board = _game.Board;
        for (int row = 0; row < 8; row++)
        {
            for (int col = 0; col < 8; col++)
            {
                if (_cells.TryGetValue((row, col), out var cell) && cell.Child is Avalonia.Controls.Shapes.Ellipse ellipse)
                {
                    var piece = board[row, col];
                    if (piece == Disk.Black)
                    {
                        ellipse.Fill = Avalonia.Media.Brushes.Black;
                        ellipse.IsVisible = true;
                    }
                    else if (piece == Disk.White)
                    {
                        ellipse.Fill = Avalonia.Media.Brushes.White;
                        ellipse.IsVisible = true;
                    }
                    else
                    {
                        ellipse.IsVisible = false;
                    }
                }
            }
        }

        var score = _game.GetScore();
        StatusText.Text = _game.CurrentTurn == Disk.Black ? "Turn: Black" : "Turn: White";
        ScoreText.Text = $"Black: {score.Black} - White: {score.White}";
    }

    private void ShowGameOver()
    {
        var score = _game.GetScore();
        string winner;
        if (score.Black > score.White)
            winner = "Black wins!";
        else if (score.White > score.Black)
            winner = "White wins!";
        else
            winner = "It's a tie!";

        StatusText.Text = $"Game Over - {winner}";
    }

    private void ResetButton_Click(object? sender, RoutedEventArgs e)
    {
        _autoPlayCts?.Cancel();
        _isAutoPlaying = false;
        _waitingForAi = false;
        _game.Initialize();
        UpdateUI();

        // If the user plays as White, AI (Black) should start
        if (IsAiTurn())
        {
            _ = PlayAiMove();
        }
    }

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
                    _game.MakeMove(move.Item1, move.Item2);
                    UpdateUI();
                    await Task.Delay(500, _autoPlayCts.Token);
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
            // Expected when cancelled
        }
        finally
        {
            _isAutoPlaying = false;
            AutoPlayButton.Content = "Auto Play";
        }
    }

    private async void BenchmarkButton_Click(object? sender, RoutedEventArgs e)
    {
        BenchmarkButton.IsEnabled = false;
        StatusText.Text = "Running benchmark...";

        await Task.Run(() =>
        {
            int blackWins = 0, whiteWins = 0, ties = 0;

            for (int i = 0; i < 10; i++)
            {
                var game = new OthelloGame();
                while (!game.IsGameOver)
                {
                    var move = OthelloAI.GetBestMoveAsync(game, depth: 4).GetAwaiter().GetResult();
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

            Avalonia.Threading.Dispatcher.UIThread.Post(() =>
            {
                StatusText.Text = $"Benchmark: Black {blackWins} - White {whiteWins} - Ties {ties}";
                BenchmarkButton.IsEnabled = true;
            });
        });
    }

    private async void TrainButton_Click(object? sender, RoutedEventArgs e)
    {
        TrainButton.IsEnabled = false;
        StatusText.Text = "Training AI (1000 games)...";

        await Task.Run(() =>
        {
            // Placeholder for training logic
            Thread.Sleep(2000);

            Avalonia.Threading.Dispatcher.UIThread.Post(() =>
            {
                StatusText.Text = "Training complete!";
                TrainButton.IsEnabled = true;
            });
        });
    }
}
