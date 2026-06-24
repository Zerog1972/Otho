using System;
using System.Collections.Generic;
using System.Linq;

namespace Otho
{
    /// <summary>
    /// Représente les états possibles d'une case du plateau : vide, pion Noir ou pion Blanc.
    /// </summary>
    public enum Disk { None, Black, White }

    /// <summary>
    /// Classe principale gérant la logique et les règles du jeu Othello (Reversi).
    /// Contient l'état du plateau 8x8, la gestion des tours, la validation des coups
    /// et le calcul des pions retournés.
    /// </summary>
    public class OthelloGame
    {
        /// <summary>Taille du plateau de jeu (8x8).</summary>
        public const int BoardSize = 8;

        /// <summary>Plateau de jeu représenté par une matrice 2D de pions (Disk).</summary>
        public Disk[,] Board { get; private set; }

        /// <summary>Couleur du joueur dont c'est le tour actuel.</summary>
        public Disk CurrentTurn { get; private set; }

        /// <summary>Indique si la partie est terminée (plus aucun coup possible pour aucun joueur).</summary>
        public bool IsGameOver { get; private set; }

        /// <summary>
        /// Constructeur principal. Initialise le plateau et configure la position de départ standard.
        /// </summary>
        public OthelloGame()
        {
            Board = new Disk[BoardSize, BoardSize];
            Initialize();
        }

        /// <summary>
        /// Initialise ou réinitialise le jeu avec la configuration de départ standard :
        /// 2 pions noirs et 2 pions blancs placés au centre du plateau.
        /// Le premier tour est attribué aux Noirs.
        /// </summary>
        public void Initialize()
        {
            Board = new Disk[BoardSize, BoardSize];
            // Configuration standard d'Othello : 4 pions centraux en diagonale
            Board[3, 3] = Disk.White;
            Board[3, 4] = Disk.Black;
            Board[4, 3] = Disk.Black;
            Board[4, 4] = Disk.White;

            CurrentTurn = Disk.Black;
            IsGameOver = false;
        }

        /// <summary>
        /// Charge un état de jeu personnalisé (utilisé notamment pour les tests unitaires).
        /// Vérifie la taille du plateau et recalcule l'état de la partie (fin de partie, pass).
        /// </summary>
        /// <param name="board">Matrice 8x8 représentant le plateau.</param>
        /// <param name="turn">Couleur du joueur dont c'est le tour.</param>
        public void LoadState(Disk[,] board, Disk turn)
        {
            if (board.GetLength(0) != BoardSize || board.GetLength(1) != BoardSize)
                throw new ArgumentException("Taille de plateau invalide");

            Array.Copy(board, Board, board.Length);
            CurrentTurn = turn;
            IsGameOver = false;

            // Vérifie immédiatement l'état du jeu : pass ou fin de partie
            CheckGameState();
        }

        /// <summary>
        /// Vérifie l'état du jeu après un changement d'état.
        /// Si le joueur actuel n'a pas de coup valide, on passe automatiquement au tour adverse.
        /// Si aucun des deux joueurs n'a de coup, la partie est terminée.
        /// </summary>
        private void CheckGameState()
        {
            if (!HasValidMoves(CurrentTurn))
            {
                var opponent = CurrentTurn == Disk.Black ? Disk.White : Disk.Black;
                if (HasValidMoves(opponent))
                {
                    // Le joueur actuel n'a pas de coup : son tour est passé à l'adversaire
                    CurrentTurn = opponent;
                }
                else
                {
                    // Aucun joueur n'a de coup valide : fin de la partie
                    IsGameOver = true;
                }
            }
        }

        /// <summary>
        /// Constructeur privé utilisé uniquement pour le clonage profond de l'état du jeu.
        /// Permet à l'IA de simuler des coups sans modifier la partie en cours.
        /// </summary>
        private OthelloGame(Disk[,] board, Disk currentTurn, bool isGameOver)
        {
            Board = new Disk[BoardSize, BoardSize];
            Array.Copy(board, Board, board.Length);
            CurrentTurn = currentTurn;
            IsGameOver = isGameOver;
        }

        /// <summary>
        /// Crée une copie indépendante (clone profond) de l'état actuel du jeu.
        /// Utilisé par l'IA pour explorer l'arbre de recherche sans effet de bord.
        /// </summary>
        public OthelloGame Clone()
        {
            return new OthelloGame(Board, CurrentTurn, IsGameOver);
        }

        /// <summary>
        /// Vérifie si un coup est valide pour un joueur donné à une position spécifique.
        /// Un coup est valide si la case est vide et qu'elle permet de retourner
        /// au moins un pion adverse (vérification dans les 8 directions).
        /// </summary>
        /// <param name="row">Ligne de la case (0-7).</param>
        /// <param name="col">Colonne de la case (0-7).</param>
        /// <param name="player">Couleur du joueur qui souhaite jouer.</param>
        /// <returns>True si le coup est valide, False sinon.</returns>
        public bool IsValidMove(int row, int col, Disk player)
        {
            // Vérifie si les coordonnées sont dans les limites du plateau
            if (row < 0 || row >= BoardSize || col < 0 || col >= BoardSize) return false;
            // La case doit être vide
            if (Board[row, col] != Disk.None) return false;

            // Le coup est valide s'il retourne au moins un pion adverse
            return GetFlippableDisks(row, col, player).Any();
        }

        /// <summary>
        /// Tente de jouer un coup aux coordonnées spécifiées pour le joueur actuel.
        /// Si le coup est valide, place le pion, retourne les pions adverses encadrés
        /// et passe au tour suivant.
        /// </summary>
        /// <param name="row">Ligne où placer le pion (0-7).</param>
        /// <param name="col">Colonne où placer le pion (0-7).</param>
        /// <returns>True si le coup a été joué avec succès, False si invalide.</returns>
        public bool MakeMove(int row, int col)
        {
            if (IsGameOver) return false;

            var flips = GetFlippableDisks(row, col, CurrentTurn);
            if (flips.Count == 0) return false;

            // Place le nouveau pion sur la case choisie
            Board[row, col] = CurrentTurn;
            // Retourne tous les pions adverses encadrés
            foreach (var flip in flips)
            {
                Board[flip.Item1, flip.Item2] = CurrentTurn;
            }

            SwitchTurn();
            return true;
        }

        /// <summary>
        /// Change le tour du joueur après un coup valide.
        /// Gère les situations où un joueur doit passer son tour (aucun coup valide)
        /// ou si la partie est terminée (aucun coup possible pour les deux joueurs).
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
                // L'adversaire n'a pas de coup valide.
                // Vérifie si le joueur actuel peut encore jouer
                if (!HasValidMoves(CurrentTurn))
                {
                    // Aucun joueur ne peut jouer : fin de la partie
                    IsGameOver = true;
                }
                // Sinon : le tour reste au joueur actuel (l'adversaire passe son tour)
            }
        }

        /// <summary>
        /// Vérifie si un joueur possède au moins un coup valide sur l'ensemble du plateau.
        /// </summary>
        /// <param name="player">Couleur du joueur à vérifier.</param>
        /// <returns>True si le joueur a au moins un coup possible, False sinon.</returns>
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
        /// Calcule la liste des pions adverses qui seraient retournés si un joueur
        /// plaçait un pion à la position donnée.
        /// Parcourt les 8 directions (horizontales, verticales et diagonales) à partir
        /// de la case cible pour trouver les alignements de pions adverses encadrés.
        /// </summary>
        /// <param name="r">Ligne de la case cible.</param>
        /// <param name="c">Colonne de la case cible.</param>
        /// <param name="player">Couleur du joueur qui pose le pion.</param>
        /// <returns>Liste des coordonnées des pions à retourner.</returns>
        private List<Tuple<int, int>> GetFlippableDisks(int r, int c, Disk player)
        {
            var disksToFlip = new List<Tuple<int, int>>();
            var opponent = player == Disk.Black ? Disk.White : Disk.Black;
            // Directions de déplacement : les combinaisons de -1, 0, 1 sur les 2 axes
            // Cela couvre les 8 directions : N, NE, E, SE, S, SO, O, NO
            int[] directions = { -1, 0, 1 };

            foreach (var dr in directions)
            {
                foreach (var dc in directions)
                {
                    if (dr == 0 && dc == 0) continue;

                    int nr = r + dr;
                    int nc = c + dc;
                    var potentialFlips = new List<Tuple<int, int>>();

                    // Avance dans la direction tant qu'on trouve des pions adverses consécutifs
                    while (nr >= 0 && nr < BoardSize && nc >= 0 && nc < BoardSize && Board[nr, nc] == opponent)
                    {
                        potentialFlips.Add(new Tuple<int, int>(nr, nc));
                        nr += dr;
                        nc += dc;
                    }

                    // Si la chaîne de pions adverses se termine par un pion du joueur actuel,
                    // alors tous les pions intermédiaires sont capturés
                    if (nr >= 0 && nr < BoardSize && nc >= 0 && nc < BoardSize && Board[nr, nc] == player && potentialFlips.Count > 0)
                    {
                        disksToFlip.AddRange(potentialFlips);
                    }
                }
            }
            return disksToFlip;
        }

        /// <summary>
        /// Calcule et retourne le score actuel de la partie :
        /// le nombre de pions Noirs et le nombre de pions Blancs sur le plateau.
        /// </summary>
        /// <returns>Tuple contenant le compte des pions (Black, White).</returns>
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