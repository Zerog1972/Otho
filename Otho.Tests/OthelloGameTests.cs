using Xunit;
using Otho;
using System.Linq;

namespace Otho.Tests
{
    /// <summary>
    /// Tests unitaires pour la classe OthelloGame.
    /// Vérifie la configuration initiale, les coups valides, les retournements de pions,
    /// la gestion des passes et la détection de fin de partie.
    /// </summary>
    public class OthelloGameTests
    {
        /// <summary>
        /// Teste la configuration initiale du plateau :
        /// - Vérifie que les 4 pions centraux sont correctement placés (2 noirs, 2 blancs)
        /// - Vérifie le score initial (2-2)
        /// - Vérifie que le premier tour est attribué aux Noirs
        /// </summary>
        [Fact]
        public void InitialBoard_SetupIsCorrect()
        {
            var game = new OthelloGame();

            // Vérifie la disposition des 4 pions centraux
            Assert.Equal(Disk.White, game.Board[3, 3]);
            Assert.Equal(Disk.Black, game.Board[3, 4]);
            Assert.Equal(Disk.Black, game.Board[4, 3]);
            Assert.Equal(Disk.White, game.Board[4, 4]);

            // Vérifie le score initial
            var scores = game.GetScore();
            Assert.Equal(2, scores.Black);
            Assert.Equal(2, scores.White);

            // Vérifie que les Noirs commencent
            Assert.Equal(Disk.Black, game.CurrentTurn);
        }

        /// <summary>
        /// Teste les coups valides en début de partie.
        /// Les coups possibles pour les Noirs sont : (2,3), (3,2), (4,5), (5,4).
        /// Vérifie qu'un coup valide est bien reconnu et qu'un coup invalide est rejeté.
        /// </summary>
        [Fact]
        public void ValidMoves_StartOfGame_AreCorrect()
        {
            var game = new OthelloGame();

            // Les Noirs commencent. Coups valides standards pour Othello :
            // (2,3), (3,2), (4,5), (5,4)
            // Vérifie que (2,3) est un coup valide
            Assert.True(game.IsValidMove(2, 3, Disk.Black));
            // Vérifie que (0,0) est un coup invalide
            Assert.False(game.IsValidMove(0, 0, Disk.Black));
        }

        /// <summary>
        /// Teste qu'un coup valide retourne bien les pions adverses.
        /// Le Noir joue en (2,3), ce qui doit capturer le pion Blanc en (3,3).
        /// Vérifie ensuite que le tour passe aux Blancs.
        /// </summary>
        [Fact]
        public void MakeMove_FlipsOpponentDisks()
        {
            var game = new OthelloGame();
            // Le Noir joue en (2,3) - capture le pion Blanc en (3,3)
            Assert.True(game.MakeMove(2, 3));

            Assert.Equal(Disk.Black, game.Board[2, 3]); // Nouveau pion
            Assert.Equal(Disk.Black, game.Board[3, 3]); // Pion retourné

            // Le tour doit passer aux Blancs
            Assert.Equal(Disk.White, game.CurrentTurn);
        }

        /// <summary>
        /// Teste le mécanisme de "pass" : si un joueur n'a aucun coup valide,
        /// le tour passe automatiquement à son adversaire.
        /// 
        /// Scénario : Plateau avec la ligne 0 remplie de Blancs et la ligne 1 remplie de Noirs.
        /// Le Noir n'a aucun coup valide car aucun pion adverse n'est encadrable.
        /// Le Blanc a des coups possibles. Le tour doit donc passer au Blanc.
        /// </summary>
        [Fact]
        public void PassTurn_WhenNoMoves_SwitchesToOpponent()
        {
            var game = new OthelloGame();
            var board = new Disk[8, 8];

            // Configure un plateau où le Noir (joueur actuel) n'a aucun coup,
            // mais le Blanc (adversaire) en a.
            // Ligne 0 : 8 pions Blancs
            // Ligne 1 : 8 pions Noirs
            // Le Noir ne peut placer nulle part : aucun encadrement possible.
            // Le Blanc peut placer en ligne 2 pour capturer les Noirs de la ligne 1.
            for (int c = 0; c < 8; c++) board[0, c] = Disk.White;
            for (int c = 0; c < 8; c++) board[1, c] = Disk.Black;

            game.LoadState(board, Disk.Black);

            // LoadState appelle CheckGameState qui doit détecter que le Noir n'a pas de coup
            // et passer automatiquement le tour au Blanc
            Assert.Equal(Disk.White, game.CurrentTurn);
            Assert.False(game.IsGameOver);
        }

        /// <summary>
        /// Teste que la partie se termine quand aucun des deux joueurs ne peut jouer.
        /// Un plateau vide ne permet aucun coup pour personne.
        /// </summary>
        [Fact]
        public void GameEnds_WhenNeitherCanMove()
        {
            var game = new OthelloGame();
            var board = new Disk[8, 8];
            // Plateau vide = aucun coup possible pour aucun joueur

            game.LoadState(board, Disk.Black);

            Assert.True(game.IsGameOver);
        }
    }
}