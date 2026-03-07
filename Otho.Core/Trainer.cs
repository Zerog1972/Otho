using System;
using System.Threading.Tasks;

namespace Otho
{
    /// <summary>
    /// Classe responsable de l'entraînement de l'IA via un algorithme génétique simple.
    /// Fait s'affronter des versions mutées des poids pour trouver une meilleure stratégie.
    /// </summary>
    public class Trainer
    {
        private Random rng = new Random();

        /// <summary>
        /// Lance une session d'entraînement sur un nombre défini de parties.
        /// </summary>
        /// <param name="totalGames">Nombre total de parties à simuler.</param>
        /// <param name="progressCallback">Action appelée pour rapporter la progression (texte).</param>
        /// <returns>La meilleure matrice de poids trouvée.</returns>
        public async Task<int[,]> RunTraining(int totalGames, Action<string> progressCallback)
        {
            // Commence avec les meilleurs poids actuels
            int[,] currentBestWeights = (int[,])OthelloAI.Weights.Clone();
            int gamesPlayed = 0;
            int generation = 1;

            // Nombre de parties par génération (match confrontation)
            int gamesPerMatch = 10; // 5 parties Noir, 5 parties Blanc
            
            while (gamesPlayed < totalGames)
            {
                // Crée un challenger avec des mutations aléatoires
                int[,] challengerWeights = Mutate(currentBestWeights);
                
                int challengerWins = 0;
                int bestWins = 0;
                int draws = 0;

                progressCallback?.Invoke($"Generation {generation}: Testing Mutation...");

                for (int match = 0; match < gamesPerMatch; match++)
                {
                    // Alterne les couleurs : Pair = Le Champion est Noir, Impair = Le Champion est Blanc
                    bool bestIsBlack = match % 2 == 0;
                    
                    var game = new OthelloGame();
                    
                    while (!game.IsGameOver)
                    {
                        var player = game.CurrentTurn;
                        int[,] activeWeights;
                        
                        // Détermine quels poids utiliser pour le joueur actuel
                        if (player == Disk.Black)
                            activeWeights = bestIsBlack ? currentBestWeights : challengerWeights;
                        else
                            activeWeights = bestIsBlack ? challengerWeights : currentBestWeights;

                        // Utilise une profondeur de 2 pour la rapidité de l'entraînement
                        var move = await OthelloAI.GetBestMoveAsync(game, 2, activeWeights);
                        
                        if (move != null)
                        {
                            game.MakeMove(move.Item1, move.Item2);
                        }
                        else
                        {
                            // Cas de blocage ou fin de partie non détectée
                            if (!game.HasValidMoves(game.CurrentTurn))
                            {
                                // Force l'arrêt si on est bloqué
                                break; 
                            }
                        }
                    }

                    var scores = game.GetScore();
                    if (bestIsBlack)
                    {
                        if (scores.Black > scores.White) bestWins++;
                        else if (scores.White > scores.Black) challengerWins++;
                        else draws++;
                    }
                    else
                    {
                        // Le Champion est Blanc
                        if (scores.White > scores.Black) bestWins++;
                        else if (scores.Black > scores.White) challengerWins++;
                        else draws++;
                    }

                    gamesPlayed++;
                    if (gamesPlayed >= totalGames) break;
                    
                    progressCallback?.Invoke($"Gen {generation}: Game {match+1}/{gamesPerMatch} - Global: {gamesPlayed}/{totalGames} | Best: {bestWins} Challenger: {challengerWins}");
                }

                if (challengerWins > bestWins)
                {
                    // Le Challenger gagne et devient le nouveau champion
                    currentBestWeights = challengerWeights;
                    progressCallback?.Invoke($"Gen {generation} Result: Challenger IMPROVED! ({challengerWins} - {bestWins})");
                }
                else
                {
                    progressCallback?.Invoke($"Gen {generation} Result: Challenger rejected. ({challengerWins} - {bestWins})");
                }

                generation++;
            }

            return currentBestWeights;
        }

        /// <summary>
        /// Applique des mutations aléatoires légères sur une matrice de poids.
        /// </summary>
        private int[,] Mutate(int[,] source)
        {
            int[,] mutated = (int[,])source.Clone();
            int mutations = rng.Next(1, 5); // Change 1 à 4 poids

            for (int i = 0; i < mutations; i++)
            {
                int r = rng.Next(8);
                int c = rng.Next(8);
                
                // Ajoute du bruit entre -10 et 10
                int delta = rng.Next(-10, 11);
                mutated[r, c] += delta;
            }
            return mutated;
        }
    }
}
