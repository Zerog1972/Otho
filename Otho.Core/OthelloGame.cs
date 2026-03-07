using System;
using System.Collections.Generic;
using System.Linq;

namespace Otho
{
    /// <summary>
    /// Représente les états possibles d'une case : Vide, Noir ou Blanc.
    /// </summary>
    public enum Disk { None, Black, White }

    /// <summary>
    /// Classe principale gérant la logique du jeu Othello.
    /// Contient l'état du plateau, la gestion des tours et la validation des coups.
    /// </summary>
    public class OthelloGame
    {
        public const int BoardSize = 8;
        public Disk[,] Board { get; private set; }
        public Disk CurrentTurn { get; private set; }
        public bool IsGameOver { get; private set; }

        public OthelloGame()
        {
            // Initialize property to satisfy compiler, actual init in Initialize()
            Board = new Disk[BoardSize, BoardSize]; 
            Initialize();
        }

        /// <summary>
        /// Initialise ou réinitialise le jeu avec la configuration de départ standard.
        /// </summary>
        public void Initialize()
        {
            // Board re-allocation is fine or just clear it
            Board = new Disk[BoardSize, BoardSize];
            // Configuration standard d'Othello (2 pions noirs, 2 pions blancs au centre)
            Board[3, 3] = Disk.White;
            Board[3, 4] = Disk.Black;
            Board[4, 3] = Disk.Black;
            Board[4, 4] = Disk.White;

            CurrentTurn = Disk.Black;
            IsGameOver = false;
        }

        // Added for testing purposes
        public void LoadState(Disk[,] board, Disk turn)
        {
            if (board.GetLength(0) != BoardSize || board.GetLength(1) != BoardSize)
                throw new ArgumentException("Invalid board size");
            
            Array.Copy(board, Board, board.Length);
            CurrentTurn = turn;
            IsGameOver = false; // Will need to be re-evaluated if no moves?
            
            // Check if game is over immediately or if current player must pass?
            // SwitchTurn checks valid moves for CurrentTurn. But SwitchTurn is private and called by MakeMove.
            // If we load a state, we might want to check game over status.
            CheckGameState();
        }

        private void CheckGameState()
        {
             if (!HasValidMoves(CurrentTurn))
             {
                 // Check opponent
                 var opponent = CurrentTurn == Disk.Black ? Disk.White : Disk.Black;
                 if (HasValidMoves(opponent))
                 {
                     // Pass turn
                     CurrentTurn = opponent;
                 }
                 else
                 {
                     IsGameOver = true;
                 }
             }
        }

        /// <summary>
        /// Constructeur privé utilisé pour le clonage de l'état du jeu.
        /// </summary>
        private OthelloGame(Disk[,] board, Disk currentTurn, bool isGameOver)
        {
            Board = new Disk[BoardSize, BoardSize];
            Array.Copy(board, Board, board.Length);
            CurrentTurn = currentTurn;
            IsGameOver = isGameOver;
        }

        /// <summary>
        /// Crée une copie profonde de l'état actuel du jeu.
        /// Utile pour l'IA afin de simuler des coups sans modifier la partie en cours.
        /// </summary>
        public OthelloGame Clone()
        {
            return new OthelloGame(Board, CurrentTurn, IsGameOver);
        }

        /// <summary>
        /// Vérifie si un coup est valide pour un joueur donné à une position spécifique.
        /// </summary>
        public bool IsValidMove(int row, int col, Disk player)
        {
            // Vérifie si les coordonnées sont dans le plateau
            if (row < 0 || row >= BoardSize || col < 0 || col >= BoardSize) return false;
            // La case doit être vide
            if (Board[row, col] != Disk.None) return false;

            // Le coup est valide s'il retourne au moins un pion adverse
            return GetFlippableDisks(row, col, player).Any();
        }

        /// <summary>
        /// Tente de jouer un coup aux coordonnées spécifiées.
        /// Retourne vrai si le coup a été joué, faux sinon.
        /// Met à jour le plateau et passe au tour suivant.
        /// </summary>
        public bool MakeMove(int row, int col)
        {
            if (IsGameOver) return false;
            
            var flips = GetFlippableDisks(row, col, CurrentTurn);
            if (flips.Count == 0) return false;

            // Place le pion et retourne les pions adverses encadrés
            Board[row, col] = CurrentTurn;
            foreach (var flip in flips)
            {
                Board[flip.Item1, flip.Item2] = CurrentTurn;
            }

            SwitchTurn();
            return true;
        }

        /// <summary>
        /// Change le tour du joueur.
        /// Gère les cas où un joueur doit passer son tour ou si la partie est terminée.
        /// </summary>
        private void SwitchTurn()
        {
            var opponent = CurrentTurn == Disk.Black ? Disk.White : Disk.Black;
            
            // Vérifie si l'adversaire a des coups possibles
            if (HasValidMoves(opponent))
            {
                CurrentTurn = opponent;
            }
            else
            {
                // L'adversaire n'a pas de coups. Vérifie si le joueur actuel peut encore jouer.
                if (!HasValidMoves(CurrentTurn))
                {
                    // Aucun joueur ne peut jouer : Fin de partie.
                    IsGameOver = true;
                }
                // Sinon : le tour reste au joueur actuel (l'adversaire passe son tour)
            }
        }

        /// <summary>
        /// Vérifie si un joueur possède au moins un coup valide sur le plateau.
        /// </summary>
        public bool HasValidMoves(Disk player)
        {
            for (int r = 0; r < BoardSize; r++)
            {
                for (int c = 0; c < BoardSize; c++)
                {
                   if (IsValidMove(r, c, player)) return true;
                }
            }
            return false;
        }

        /// <summary>
        /// Calcule la liste des pions adverses qui seraient retournés par un coup.
        /// Parcourt les 8 directions autour de la case posée.
        /// </summary>
        private List<Tuple<int, int>> GetFlippableDisks(int r, int c, Disk player)
        {
            var disksToFlip = new List<Tuple<int, int>>();
            var opponent = player == Disk.Black ? Disk.White : Disk.Black;
            // Directions : (-1,-1) haut-gauche à (1,1) bas-droite
            int[] directions = { -1, 0, 1 };

            foreach (var dr in directions)
            {
                foreach (var dc in directions)
                {
                    if (dr == 0 && dc == 0) continue;

                    int nr = r + dr;
                    int nc = c + dc;
                    var potentialFlips = new List<Tuple<int, int>>();

                    // Avance dans la direction tant qu'on trouve des pions adverses
                    while (nr >= 0 && nr < BoardSize && nc >= 0 && nc < BoardSize && Board[nr, nc] == opponent)
                    {
                        potentialFlips.Add(new Tuple<int, int>(nr, nc));
                        nr += dr;
                        nc += dc;
                    }

                    // Si on finit par tomber sur un pion à nous, les pions intermédiaires sont capturés
                    if (nr >= 0 && nr < BoardSize && nc >= 0 && nc < BoardSize && Board[nr, nc] == player && potentialFlips.Count > 0)
                    {
                        disksToFlip.AddRange(potentialFlips);
                    }
                }
            }
            return disksToFlip;
        }

        /// <summary>
        /// Retourne le score actuel (nombre de pions Noirs et Blancs).
        /// </summary>
        public (int Black, int White) GetScore()
        {
            int black = 0;
            int white = 0;
            foreach (var disk in Board)
            {
                if (disk == Disk.Black) black++;
                else if (disk == Disk.White) white++;
            }
            return (black, white);
        }
    }
}
