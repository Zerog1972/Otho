// IA utilisant un modèle de langage local (Ollama) pour jouer à Othello.
// Interroge un LLM (ex: qwen2.5:14b) via l'API REST d'Ollama pour choisir le meilleur coup.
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
    /// <summary>
    /// IA Othello basée sur un modèle de langage local via Ollama.
    /// Envoie la description du plateau à un LLM et parse sa réponse JSON pour obtenir le coup choisi.
    /// Utilise un ordre de coups optimisé (coins d'abord) avant d'interroger le modèle
    /// et dispose d'un mécanisme de fallback vers le premier coup de la liste ordonnée.
    /// </summary>
    public static class OllamaOthelloAI
    {
        /// <summary>Nom du modèle Ollama utilisé par défaut.</summary>
        private const string DefaultModel = "qwen2.5:14b-instruct";

        /// <summary>Client HTTP partagé pour les appels à l'API REST d'Ollama (http://127.0.0.1:11434).</summary>
        private static readonly HttpClient HttpClient = new()
        {
            BaseAddress = new Uri("http://127.0.0.1:11434"),
            Timeout = TimeSpan.FromSeconds(12)
        };

        /// <summary>
        ///
        /// Récupère le meilleur coup possible selon le modèle de langage Ollama.
        /// Ordonne d'abord les coups valides par priorité (coins > bords > centre > pièges),
        /// puis interroge le modèle. En cas d'échec, retourne le premier coup de la liste ordonnée.
        /// </summary>
        /// <param name="game">État actuel du jeu.</param>
        /// <param name="model">Nom du modèle Ollama à utiliser.</param>
        /// <param name="cancellationToken">Token d'annulation optionnel.</param>
        /// <returns>Coordonnées du meilleur coup, ou null si aucun coup n'est possible.</returns>
        public static async Task<Tuple<int, int>?> GetBestMoveAsync(OthelloGame game, string model = DefaultModel, CancellationToken cancellationToken = default)
        {
            var validMoves = GetValidMoves(game);
            if (validMoves.Count == 0)
            {
                return null;
            }

            // Ordonne les coups valides par priorité stratégique (coins en premier)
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
                            Temperature = 0.0,      // Pas de créativité, réponse déterministe
                            TopP = 0.9,             // Nucleus sampling à 90%
                            NumPredict = 12         // Limite la réponse à 12 tokens maximum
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

                    // Parse la réponse pour extraire les coordonnées du coup
                    var move = ParseMove(payload.Response, orderedValidMoves);
                    if (move != null)
                    {
                        return move;
                    }
                }
                catch
                {
                    // En cas d'erreur (timeout, réseau, etc.), on réessaie une fois
                }
            }

            // Fallback : retourne le premier coup de la liste ordonnée (le mieux classé)
            return orderedValidMoves[0];
        }

        /// <summary>
        /// Construit le prompt envoyé au modèle Ollama.
        /// Décrit le plateau, le tour actuel, les coups valides et demande une réponse JSON stricte.
        /// </summary>
        /// <param name="game">État actuel du jeu.</param>
        /// <param name="validMoves">Liste ordonnée des coups valides.</param>
        /// <returns>Prompt formaté pour le modèle de langage.</returns>
        private static string BuildPrompt(OthelloGame game, List<Tuple<int, int>> validMoves)
        {
            var sb = new StringBuilder();
            sb.AppendLine("Tu es un moteur de jeu Othello.");
            sb.AppendLine("Objectif: choisir le meilleur coup parmi les coups valides UNIQUEMENT.");
            sb.AppendLine($"Tour: {game.CurrentTurn}.");
            sb.AppendLine("Plateau 8x8 (B=Black, W=White, .=vide):");

            // Affiche le plateau ligne par ligne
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

        /// <summary>
        /// Analyse la réponse du modèle Ollama pour extraire les coordonnées du coup choisi.
        /// Essaie d'abord de parser du JSON structuré, puis une notation simple "ligne,colonne",
        /// et enfin cherche une correspondance textuelle avec les coups valides.
        /// </summary>
        /// <param name="response">Réponse textuelle du modèle.</param>
        /// <param name="validMoves">Liste des coups valides pour vérification.</param>
        /// <returns>Coordonnées du coup si trouvé et valide, null sinon.</returns>
        private static Tuple<int, int>? ParseMove(string response, List<Tuple<int, int>> validMoves)
        {
            // Essaie de matcher un objet JSON structuré : {"row":X,"col":Y}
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

            // Essaie de matcher une notation simple "ligne, colonne"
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

            // Dernier recours : cherche une correspondance textuelle dans la réponse
            foreach (var move in validMoves)
            {
                if (response.Contains($"({move.Item1},{move.Item2})", StringComparison.Ordinal))
                {
                    return move;
                }
            }

            return null;
        }

        /// <summary>
        /// Récupère tous les coups valides pour le joueur actuel.
        /// </summary>
        /// <param name="game">État actuel du jeu.</param>
        /// <returns>Liste des coordonnées des coups valides.</returns>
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

        /// <summary>
        /// Ordonne les coups valides selon une heuristique stratégique :
        /// - Les coins sont prioritaires (score 1000)
        /// - Les bords sont très importants (score 200)
        /// - Les cases adjacentes aux coins sont pénalisées (score -250 à -180) car dangereuses
        /// - Les autres coups sont évalués sur la différence de mobilité après le coup
        /// </summary>
        /// <param name="game">État actuel du jeu.</param>
        /// <param name="moves">Liste des coups à ordonner.</param>
        /// <returns>Liste des coups triés par ordre décroissant de priorité.</returns>
        private static List<Tuple<int, int>> OrderValidMoves(OthelloGame game, List<Tuple<int, int>> moves)
        {
            int ScoreMove(Tuple<int, int> move)
            {
                int r = move.Item1;
                int c = move.Item2;

                // Les coins : très haute priorité stratégique
                if ((r == 0 || r == 7) && (c == 0 || c == 7)) return 1000;
                // Les bords : bonne priorité
                if (r == 0 || r == 7 || c == 0 || c == 7) return 200;

                // Cases immédiatement adjacentes aux coins : dangereuses, à éviter
                if ((r == 1 || r == 6) && (c == 1 || c == 6)) return -250;
                if ((r == 1 || r == 6) && (c == 0 || c == 7)) return -180;
                if ((c == 1 || c == 6) && (r == 0 || r == 7)) return -180;

                // Pour les autres coups, évalue la mobilité relative
                var clone = game.Clone();
                bool played = clone.MakeMove(r, c);
                if (!played) return int.MinValue;

                int myMobility = CountValidMoves(clone, clone.CurrentTurn == Disk.Black ? Disk.White : Disk.Black);
                int oppMobility = CountValidMoves(clone, clone.CurrentTurn);

                return 30 * (myMobility - oppMobility);
            }

            return moves.OrderByDescending(ScoreMove).ToList();
        }

        /// <summary>
        /// Compte le nombre de coups valides pour un joueur donné.
        /// Utilisé pour évaluer la mobilité relative dans l'ordonnancement des coups.
        /// </summary>
        /// <param name="game">État du jeu.</param>
        /// <param name="player">Couleur du joueur.</param>
        /// <returns>Nombre de coups valides pour ce joueur.</returns>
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

        /// <summary>
        /// Requête adressée à l'API /api/generate d'Ollama.
        /// </summary>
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

        /// <summary>
        /// Options de génération pour le modèle Ollama (température, top_p, tokens).
        /// </summary>
        private sealed class OllamaOptions
        {
            [JsonPropertyName("temperature")]
            public double Temperature { get; set; }

            [JsonPropertyName("top_p")]
            public double TopP { get; set; }

            [JsonPropertyName("num_predict")]
            public int NumPredict { get; set; }
        }

        /// <summary>
        /// Réponse de l'API /api/generate d'Ollama contenant le texte généré.
        /// </summary>
        private sealed class OllamaGenerateResponse
        {
            [JsonPropertyName("response")]
            public string? Response { get; set; }
        }
    }
}