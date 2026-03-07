using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Json;
using System.Text;
using System.Text.RegularExpressions;
using System.Text.Json.Serialization;
using System.Threading;
using System.Threading.Tasks;

namespace Otho
{
    public static class OllamaOthelloAI
    {
        private const string DefaultModel = "qwen2.5:14b-instruct";
        private static readonly HttpClient HttpClient = new()
        {
            BaseAddress = new Uri("http://127.0.0.1:11434"),
            Timeout = TimeSpan.FromSeconds(12)
        };

        public static async Task<Tuple<int, int>?> GetBestMoveAsync(OthelloGame game, string model = DefaultModel, CancellationToken cancellationToken = default)
        {
            var validMoves = GetValidMoves(game);
            if (validMoves.Count == 0)
            {
                return null;
            }

            var orderedValidMoves = OrderValidMoves(game, validMoves);

            for (int attempt = 0; attempt < 2; attempt++)
            {
                try
                {
                    var request = new OllamaGenerateRequest
                    {
                        Model = model,
                        Prompt = BuildPrompt(game, orderedValidMoves),
                        Stream = false,
                        Options = new OllamaOptions
                        {
                            Temperature = 0.0,
                            TopP = 0.9,
                            NumPredict = 12
                        }
                    };

                    using var response = await HttpClient.PostAsJsonAsync("/api/generate", request, cancellationToken);
                    if (!response.IsSuccessStatusCode)
                    {
                        continue;
                    }

                    var payload = await response.Content.ReadFromJsonAsync<OllamaGenerateResponse>(cancellationToken: cancellationToken);
                    if (string.IsNullOrWhiteSpace(payload?.Response))
                    {
                        continue;
                    }

                    var move = ParseMove(payload.Response, orderedValidMoves);
                    if (move != null)
                    {
                        return move;
                    }
                }
                catch
                {
                    // Retry once, then fallback below.
                }
            }

            return orderedValidMoves[0];
        }

        private static string BuildPrompt(OthelloGame game, List<Tuple<int, int>> validMoves)
        {
            var sb = new StringBuilder();
            sb.AppendLine("Tu es un moteur de jeu Othello.");
            sb.AppendLine("Objectif: choisir le meilleur coup parmi les coups valides UNIQUEMENT.");
            sb.AppendLine($"Tour: {game.CurrentTurn}.");
            sb.AppendLine("Plateau 8x8 (B=Black, W=White, .=vide):");

            for (int r = 0; r < OthelloGame.BoardSize; r++)
            {
                for (int c = 0; c < OthelloGame.BoardSize; c++)
                {
                    sb.Append(game.Board[r, c] switch
                    {
                        Disk.Black => 'B',
                        Disk.White => 'W',
                        _ => '.'
                    });
                }
                sb.AppendLine();
            }

            sb.AppendLine("Coups valides (0-based):");
            sb.AppendLine(string.Join(" ", validMoves.Select(m => $"({m.Item1},{m.Item2})")));
            sb.AppendLine("Réponse obligatoire: uniquement un objet JSON sur une ligne, sans texte autour.");
            sb.AppendLine("Format exact: {\"row\":<0-7>,\"col\":<0-7>}");
            sb.AppendLine("Exemple: {\"row\":2,\"col\":3}");

            return sb.ToString();
        }

        private static Tuple<int, int>? ParseMove(string response, List<Tuple<int, int>> validMoves)
        {
            var jsonMatch = Regex.Match(response, @"\{\s*\""row\""\s*:\s*([0-7])\s*,\s*\""col\""\s*:\s*([0-7])\s*\}", RegexOptions.IgnoreCase);
            if (jsonMatch.Success)
            {
                int row = int.Parse(jsonMatch.Groups[1].Value);
                int col = int.Parse(jsonMatch.Groups[2].Value);
                var jsonMove = new Tuple<int, int>(row, col);
                if (validMoves.Any(m => m.Item1 == jsonMove.Item1 && m.Item2 == jsonMove.Item2))
                {
                    return jsonMove;
                }
            }

            var simpleMatch = Regex.Match(response, @"([0-7])\s*,\s*([0-7])");
            if (simpleMatch.Success)
            {
                int row = int.Parse(simpleMatch.Groups[1].Value);
                int col = int.Parse(simpleMatch.Groups[2].Value);
                var simpleMove = new Tuple<int, int>(row, col);
                if (validMoves.Any(m => m.Item1 == simpleMove.Item1 && m.Item2 == simpleMove.Item2))
                {
                    return simpleMove;
                }
            }

            foreach (var move in validMoves)
            {
                if (response.Contains($"({move.Item1},{move.Item2})", StringComparison.Ordinal))
                {
                    return move;
                }
            }

            return null;
        }

        private static List<Tuple<int, int>> GetValidMoves(OthelloGame game)
        {
            var moves = new List<Tuple<int, int>>();
            for (int r = 0; r < OthelloGame.BoardSize; r++)
            {
                for (int c = 0; c < OthelloGame.BoardSize; c++)
                {
                    if (game.IsValidMove(r, c, game.CurrentTurn))
                    {
                        moves.Add(new Tuple<int, int>(r, c));
                    }
                }
            }
            return moves;
        }

        private static List<Tuple<int, int>> OrderValidMoves(OthelloGame game, List<Tuple<int, int>> moves)
        {
            int ScoreMove(Tuple<int, int> move)
            {
                int r = move.Item1;
                int c = move.Item2;

                if ((r == 0 || r == 7) && (c == 0 || c == 7)) return 1000;
                if (r == 0 || r == 7 || c == 0 || c == 7) return 200;

                if ((r == 1 || r == 6) && (c == 1 || c == 6)) return -250;
                if ((r == 1 || r == 6) && (c == 0 || c == 7)) return -180;
                if ((c == 1 || c == 6) && (r == 0 || r == 7)) return -180;

                var clone = game.Clone();
                bool played = clone.MakeMove(r, c);
                if (!played) return int.MinValue;

                int myMobility = CountValidMoves(clone, clone.CurrentTurn == Disk.Black ? Disk.White : Disk.Black);
                int oppMobility = CountValidMoves(clone, clone.CurrentTurn);

                return 30 * (myMobility - oppMobility);
            }

            return moves.OrderByDescending(ScoreMove).ToList();
        }

        private static int CountValidMoves(OthelloGame game, Disk player)
        {
            int count = 0;
            for (int r = 0; r < OthelloGame.BoardSize; r++)
            {
                for (int c = 0; c < OthelloGame.BoardSize; c++)
                {
                    if (game.IsValidMove(r, c, player))
                    {
                        count++;
                    }
                }
            }
            return count;
        }

        private sealed class OllamaGenerateRequest
        {
            [JsonPropertyName("model")]
            public string Model { get; set; } = DefaultModel;

            [JsonPropertyName("prompt")]
            public string Prompt { get; set; } = string.Empty;

            [JsonPropertyName("stream")]
            public bool Stream { get; set; }

            [JsonPropertyName("options")]
            public OllamaOptions? Options { get; set; }
        }

        private sealed class OllamaOptions
        {
            [JsonPropertyName("temperature")]
            public double Temperature { get; set; }

            [JsonPropertyName("top_p")]
            public double TopP { get; set; }

            [JsonPropertyName("num_predict")]
            public int NumPredict { get; set; }
        }

        private sealed class OllamaGenerateResponse
        {
            [JsonPropertyName("response")]
            public string? Response { get; set; }
        }
    }
}
