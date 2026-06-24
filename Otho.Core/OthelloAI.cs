using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace Otho
{
    /// <summary>
    /// Classe statique implémentant l'Intelligence Artificielle pour le jeu Othello.
    /// Utilise l'algorithme Minimax avec élagage Alpha-Beta pour choisir le meilleur coup.
    /// L'évaluation positionnelle utilise une matrice de poids configurables (entraînables).
    /// </summary>
    public static class OthelloAI
    {
        /// <summary>
        /// Matrice de poids 8x8 pour l'évaluation positionnelle du plateau.
        /// Chaque case du plateau a un poids qui reflète son importance stratégique.
        /// Les poids sont rendus publics et modifiables pour permettre l'entraînement
        /// par algorithme génétique (via la classe Trainer).
        /// </summary>
        public static int[,] Weights = {
            { 118, -20,   8,  15,   7,  -3, -39, 104 },
            {  -7, -31, -18,   1,  16, -22, -51, -21 },
            { -24,  18, -28,   9,  -7,   6,  12,   5 },
            {  10,  -5, -28,   2,   8,   3,  13,   3 },
            {  -4,  -7,  -4,  23,   6,  -6,  19,  26 },
            {  14, -21,  12,  23,  -2,  14,  10,  15 },
            { -21, -55, -27, -31, -14,   3, -33,   0 },
            {  98, -12,   6,   6,  22,  18, -15,  89 }
        };

        /// <summary>
        /// Calcule le meilleur coup possible de manière asynchrone.
        /// Exécute l'algorithme sur un thread séparé pour ne pas bloquer l'interface utilisateur.
        /// </summary>
        /// <param name="game">L'état actuel du jeu.</param>
        /// <param name="depth">Profondeur de recherche (défaut: 4). Plus la valeur est élevée, plus l'IA est forte mais lente.</param>
        /// <param name="customWeights">Poids personnalisés optionnels (utilisés par l'entraînement génétique).</param>
        /// <returns>Les coordonnées du meilleur coup (Row, Col), ou null si aucun coup n'est possible.</returns>
        public static async Task<Tuple<int, int>?> GetBestMoveAsync(OthelloGame game, int depth = 4, int[,]? customWeights = null)
        {
            // Exécute sur un thread séparé pour ne pas figer l'interface utilisateur
            return await Task.Run(() => GetBestMoveAlgorithm(game, depth, customWeights ?? Weights));
        }

        /// <summary>
        /// Implémentation synchrone de l'algorithme de recherche du meilleur coup.
        /// Parcourt tous les coups valides, les évalue avec Minimax+Alpha-Beta,
        /// et retourne le coup avec la meilleure évaluation.
        /// </summary>
        private static Tuple<int, int>? GetBestMoveAlgorithm(OthelloGame game, int depth, int[,] weights)
        {
            var validMoves = GetValidMoves(game);
            if (validMoves.Count == 0) return null;

            // Mélange aléatoirement les coups de même valeur pour assurer de la variété
            var rng = new Random();
            int n = validMoves.Count;
            while (n > 1)
            {
                n--;
                int k = rng.Next(n + 1);
                var value = validMoves[k];
                validMoves[k] = validMoves[n];
                validMoves[n] = value;
            }

            Tuple<int, int>? bestMove = null;
            int bestValue = int.MinValue;
            int alpha = int.MinValue;
            int beta = int.MaxValue;

            foreach (var move in validMoves)
            {
                // Clone le jeu pour simuler le coup sans modifier la partie réelle
                var clone = game.Clone();
                clone.MakeMove(move.Item1, move.Item2);

                // Appel récursif Minimax (NegaMax : on inverse le score car c'est au tour de l'adversaire)
                int value = -Minimax(clone, depth - 1, -beta, -alpha, weights);

                if (value > bestValue)
                {
                    bestValue = value;
                    bestMove = move;
                }

                // Mise à jour de la valeur alpha pour l'élagage
                alpha = Math.Max(alpha, value);
            }

            return bestMove;
        }

        /// <summary>
        /// Algorithme Minimax avec élagage Alpha-Beta.
        /// Explore récursivement l'arbre des coups possibles jusqu'à la profondeur spécifiée.
        /// L'élagage Alpha-Beta permet de couper les branches non prometteuses,
        /// réduisant considérablement le nombre de positions à évaluer.
        /// </summary>
        /// <param name="game">État du jeu à évaluer.</param>
        /// <param name="depth">Profondeur restante à explorer.</param>
        /// <param name="alpha">Meilleure valeur trouvée pour le joueur maximisant (Noir).</param>
        /// <param name="beta">Meilleure valeur trouvée pour le joueur minimisant (Blanc).</param>
        /// <param name="weights">Matrice de poids pour l'évaluation positionnelle.</param>
        /// <returns>Score estimé de la position pour le joueur actuel.</returns>
        private static int Minimax(OthelloGame game, int depth, int alpha, int beta, int[,] weights)
        {
            // Condition d'arrêt : profondeur maximale atteinte ou fin de partie
            if (depth == 0 || game.IsGameOver)
            {
                return Evaluate(game, weights);
            }

            var validMoves = GetValidMoves(game);

            // Si aucun coup valide mais jeu non fini, on évalue la position actuelle
            // (cela correspond à un "pass" forcé)
            if (validMoves.Count == 0)
            {
                return Evaluate(game, weights);
            }

            int bestValue = int.MinValue;

            foreach (var move in validMoves)
            {
                var clone = game.Clone();
                clone.MakeMove(move.Item1, move.Item2);

                // NegaMax : on inverse le score car l'adversaire joue après
                int value = -Minimax(clone, depth - 1, -beta, -alpha, weights);

                bestValue = Math.Max(bestValue, value);
                alpha = Math.Max(alpha, value);

                // Élagage Beta : si alpha >= beta, on peut couper cette branche
                if (alpha >= beta)
                    break;
            }

            return bestValue;
        }

        /// <summary>
        /// Récupère la liste de tous les coups valides pour le joueur actuel.
        /// </summary>
        /// <param name="game">État actuel du jeu.</param>
        /// <returns>Liste des coordonnées des coups valides.</returns>
        private static List<Tuple<int, int>> GetValidMoves(OthelloGame game)
        {
            var moves = new List<Tuple<int, int>>();
            for (int r = 0; r < 8; r++)
            {
                for (int c = 0; c < 8; c++)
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
        /// Évalue la qualité du plateau pour le joueur actuel en utilisant la matrice de poids.
        /// Heuristique positionnelle : additionne les poids des cases occupées par le joueur
        /// et soustrait les poids des cases occupées par l'adversaire.
        /// </summary>
        /// <param name="game">État du jeu à évaluer.</param>
        /// <param name="weights">Matrice de poids à utiliser.</param>
        /// <returns>Score d'évaluation (positif = favorable au joueur actuel).</returns>
        private static int Evaluate(OthelloGame game, int[,] weights)
        {
            int score = 0;

            var player = game.CurrentTurn;
            var opponent = player == Disk.Black ? Disk.White : Disk.Black;

            for (int r = 0; r < 8; r++)
            {
                for (int c = 0; c < 8; c++)
                {
                    if (game.Board[r, c] == player)
                        score += weights[r, c];
                    else if (game.Board[r, c] == opponent)
                        score -= weights[r, c];
                }
            }
            return score;
        }
    }
}