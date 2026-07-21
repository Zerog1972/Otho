using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace Otho
{
    /// <summary>
    /// Classe statique g�rant l'Intelligence Artificielle pour le jeu Othello.
    /// Utilise l'algorithme Minimax avec �lagage Alpha-Beta.
    /// </summary>
    public static class OthelloAI
    {
        // Rendu public et modifiable pour l'entra�nement (Training)
        // Matrice de poids pour l'�valuation positionnelle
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
        /// Calcule le meilleur coup possible de mani�re asynchrone.
        /// </summary>
        /// <param name="game">L'�tat actuel du jeu.</param>
        /// <param name="depth">Profondeur de recherche (d�faut: 4).</param>
        /// <param name="customWeights">Poids personnalis�s optionnels (pour l'entra�nement).</param>
        /// <returns>Les coordonn�es du meilleur coup (Row, Col).</returns>
        public static async Task<Tuple<int, int>?> GetBestMoveAsync(OthelloGame game, int depth = 4, int[,]? customWeights = null)
        {
            // Ex�cute sur un thread s�par� pour ne pas figer l'interface utilisateur
            return await Task.Run(() => GetBestMoveAlgorithm(game, depth, customWeights ?? Weights));
        }

        private static Tuple<int, int>? GetBestMoveAlgorithm(OthelloGame game, int depth, int[,] weights)
        {
            var validMoves = GetValidMoves(game);
            if (validMoves.Count == 0) return null;

            // M�lange les coups pour assurer de la vari�t� quand plusieurs coups ont la m�me valeur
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
                // Clone le jeu pour simuler le coup
                var clone = game.Clone();
                clone.MakeMove(move.Item1, move.Item2);
                
                // Appel r�cursif Minimax (NegaMax : on inverse le score car c'est au tour de l'adversaire)
                int value = -Minimax(clone, depth - 1, -beta, -alpha, weights);
                
                if (value > bestValue)
                {
                    bestValue = value;
                    bestMove = move;
                }
                
                // �lagage Alpha-Beta
                alpha = Math.Max(alpha, value);
            }

            return bestMove;
        }

        private static int Minimax(OthelloGame game, int depth, int alpha, int beta, int[,] weights)
        {
            // Condition d'arr�t : profondeur atteinte ou fin de partie
            if (depth == 0 || game.IsGameOver)
            {
                return Evaluate(game, weights);
            }

            var validMoves = GetValidMoves(game);
            
            // Gestion du cas o� le joueur doit passer son tour (aucun coup mais jeu non fini)
            if (validMoves.Count == 0)
            {
                // Si le joueur actuel n'a pas de coups, on �value l'�tat actuel
                // (Id�alement, on devrait simuler un "pass", mais l'architecture actuelle simplifie ici)
                return Evaluate(game, weights); 
            }

            int bestValue = int.MinValue;

            foreach (var move in validMoves)
            {
                var clone = game.Clone();
                clone.MakeMove(move.Item1, move.Item2);
                
                int value = -Minimax(clone, depth - 1, -beta, -alpha, weights);
                
                bestValue = Math.Max(bestValue, value);
                alpha = Math.Max(alpha, value);
                
                // Coupure Beta
                if (alpha >= beta)
                    break;
            }

            return bestValue;
        }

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
        /// �value la qualit� du plateau pour le joueur actuel en utilisant la matrice de poids.
        /// </summary>
        private static int Evaluate(OthelloGame game, int[,] weights)
        {
            // Heuristique positionnelle simple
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
