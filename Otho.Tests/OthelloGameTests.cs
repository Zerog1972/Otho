using Xunit;
using Otho;
using System.Linq;

namespace Otho.Tests
{
    public class OthelloGameTests
    {
        [Fact]
        public void InitialBoard_SetupIsCorrect()
        {
            var game = new OthelloGame();
            
            // Check center pieces
            Assert.Equal(Disk.White, game.Board[3, 3]);
            Assert.Equal(Disk.Black, game.Board[3, 4]);
            Assert.Equal(Disk.Black, game.Board[4, 3]);
            Assert.Equal(Disk.White, game.Board[4, 4]);

            // Check counts
            var scores = game.GetScore();
            Assert.Equal(2, scores.Black);
            Assert.Equal(2, scores.White);

            // Check starting turn
            Assert.Equal(Disk.Black, game.CurrentTurn);
        }

        [Fact]
        public void ValidMoves_StartOfGame_AreCorrect()
        {
            var game = new OthelloGame();
            
            // Black starts. Possible moves for standard Othello:
            // (2,3), (3,2), (4,5), (5,4)
            // Let's check (2,3)
            Assert.True(game.IsValidMove(2, 3, Disk.Black));
            // Check invalid move
            Assert.False(game.IsValidMove(0, 0, Disk.Black));
        }

        [Fact]
        public void MakeMove_FlipsOpponentDisks()
        {
            var game = new OthelloGame();
            // Black plays (2,3) - captures (3,3) which is White
            Assert.True(game.MakeMove(2, 3));

            Assert.Equal(Disk.Black, game.Board[2, 3]); // New piece
            Assert.Equal(Disk.Black, game.Board[3, 3]); // Flipped piece
            
            // Turn should switch to White
            Assert.Equal(Disk.White, game.CurrentTurn);
        }

        [Fact]
        public void PassTurn_WhenNoMoves_SwitchesToOpponent()
        {
            var game = new OthelloGame();
            var board = new Disk[8, 8];
            
            // Setup a scenario where White has NO moves, but Black DOES.
            // Fill board with Black, except one White that is surrounded but creates no flips?
            // Easier: 
            // B B B
            // B W B
            // B B .
            
            // Let's create a board where Black (Current) has no moves.
            //  . . .
            //  . W .  <- (3,3)
            //  . . .
            // Only pieces are W at (3,3). 
            // Black to play. Black must flank W with another B.
            // But if there are NO Black pieces on board... 
            // Wait, if no Black pieces, Black cannot flank. So 0 valid moves.
            
            board[3, 3] = Disk.White;
            // Black has 0 pieces.
            
            // But we need to ensure Opponent (White) HAS moves?
            // If White has pieces, and Black has none.
            // White can move? Depends on if Black has pieces.
            // If Black is wiped out, usually game over or loss?
            // Rules: If you have no pieces, you definitely have no moves.
            // If Opponent has valid moves?
            // White needs to flank Black. But no Black pieces. So White has 0 moves too.
            // So Game Over.
            
            // Scenario for Pass:
            // B W B
            // W . W
            // B W B
            // All filled except center?
            
            // Let's try: 
            // Row 0: B B B B B B B B
            // Row 1: W W W W W W W W
            // All others empty.
            // Current = Black.
            // Black captures W by placing B?
            // To capture W in Row 1, I need to place B below it (Row 2).
            // (2, x). Flanks: (2,x) -> (1,x)=W -> (0,x)=B. Vertical.
            // So Black has moves.
            
            // What if Row 0 is all W?
            // Row 0: W W W W W W W W
            // Row 1: B B B B B B B B
            // Current = Black.
            // Black has pieces. Can Black capture W?
            // Needs to place B "above" W (Row -1 impossible) or sideways?
            // If Row 0 is W, Row 1 is B. 
            // If I place at Row 2 (empty).
            // (2, x) -> (1, x)=B. (0,x)=W.
            // Pattern: NEW B W. No capture (colors must be Me Opponent... Me).
            // Here: Me Me Opponent. No capture.
            // What about horizontal?
            // (2,x) ... no horizontal neighbor.
            // So Black has NO valid moves here?
            // Wait, diagonals?
            // (2,0) -> (1,1)=B ... no capture.
            
            // So this Setup should block Black.
            // Does White have moves?
            // White is Next.
            // White places at Row 2?
            // (2,x) -> (1,x)=B -> (0,x)=W.
            // Pattern: Me Opponent Me. YES.
            // So White has moves. Black has NO moves.
            // EXPECTATION: Turn switches to White immediately.
            
            for(int c=0; c<8; c++) board[0, c] = Disk.White;
            for(int c=0; c<8; c++) board[1, c] = Disk.Black;
            
            game.LoadState(board, Disk.Black);
            
            // CheckGameState is called in LoadState.
            // Since Black has no moves, but White does, it should switch to White.
            Assert.Equal(Disk.White, game.CurrentTurn);
            Assert.False(game.IsGameOver);
        }
        
        [Fact]
        public void GameEnds_WhenNeitherCanMove()
        {
            var game = new OthelloGame();
            var board = new Disk[8, 8];
            // Empty board = no moves for anyone.
            
            game.LoadState(board, Disk.Black);
            
            Assert.True(game.IsGameOver);
        }
    }
}
