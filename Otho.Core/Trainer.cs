using System;
using System.Threading.Tasks;

namespace Otho
{
    /// <summary>
    /// Classe responsable de l'entraînement de l'IA Othello via un algorithme génétique simple.
    /// Fait s'affronter des versions mutées des poids de l'IA (Minimax) pour trouver
    /// une meilleure stratégie d'évaluation positionnelle.
    /// Le champion en titre affronte un challenger muté sur une série de parties.
    /// Si le challenger gagne plus de parties, il devient le nouveau champion.
    /// </summary>
    public class Trainer
    {
        /// <summary>Générateur de nombres aléatoires pour les mutations.</summary>
        private Random rng = new Random();

        /// <summary>
        /// Lance une session d'entraînement sur un nombre défini de parties.
        /// À chaque génération, une mutation aléatoire des poids est testée contre
        /// les poids du champion actuel sur plusieurs parties (en alternant les couleurs).
        /// </summary>
        /// <param name="totalGames">Nombre total de parties à simuler.</param>
        /// <param name="progressCallback">Action appelée pour rapporter la progression sous forme de texte.</param>
        /// <returns>La meilleure matrice de poids 8x8 trouvée pendant l'entraînement.</returns>
        public async Task<int[,]> RunTraining(int totalGames, Action<string> progressCallback)
        {
            // Initialise le champion avec les meilleurs poids actuels de l'IA
            int[,] currentBestWeights = (int[,])OthelloAI.Weights.Clone();
            int gamesPlayed = 0;
            int generation = 1;

            // Nombre de parties par génération (match de confrontation)
            int gamesPerMatch = 10; // 5 parties en Noir, 5 parties en Blanc

            while (gamesPlayed < totalGames)
            {
                // Crée un challenger en appliquant des mutations aléatoires aux poids du champion
                int[,] challengerWeights = Mutate(currentBestWeights);

                int challengerWins = 0;
                int bestWins = 0;
                int draws = 0;

                progressCallback?.Invoke($"Generation {generation}: Testing Mutation...");

                for (int match = 0; match < gamesPerMatch; match++)
                {
                    // Alterne les couleurs pour éviter le biais de la première main :
                    // Pair = Le champion joue Noir, Impair = Le champion joue Blanc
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

                        // Utilise une profondeur de 2 pour accélérer l'entraînement
                        var move = await OthelloAI.GetBestMoveAsync(game, 2, activeWeights);

                        if (move != null)
                        {
                            game.MakeMove(move.Item1, move.Item2);
                        }
                        else
                        {
                            // Si aucun coup n'est disponible, vérifie si le jeu est vraiment bloqué
                            if (!game.HasValidMoves(game.CurrentTurn))
                            {
                                break; // Force l'arrêt de la partie
                            }
                        }
                    }

                    // Compte les scores de la partie
                    var scores = game.GetScore();
                    if (bestIsBlack)
                    {
                        // Le champion est Noir
                        if (scores.Black > scores.White) bestWins++;
                        else if (scores.White > scores.Black) challengerWins++;
                        else draws++;
                    }
                    else
                    {
                        // Le champion est Blanc
                        if (scores.White > scores.Black) bestWins++;
                        else if (scores.Black > scores.White) challengerWins++;
                        else draws++;
                    }

                    gamesPlayed++;
                    if (gamesPlayed >= totalGames) break;

                    progressCallback?.Invoke($"Gen {generation}: Game {match+1}/{gamesPerMatch} - Global: {gamesPlayed}/{totalGames} | Best: {bestWins} Challenger: {challengerWins}");
                }

                // Si le challenger a gagné plus de parties que le champion, il prend sa place
                if (challengerWins > bestWins)
                {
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
        /// Applique des mutations aléatoires légères sur une matrice de poids 8x8.
        /// La mutation modifie entre 1 et 4 poids aléatoires en ajoutant ou retirant
        /// une valeur comprise entre -10 et 10 à chaque poids sélectionné.
        /// </summary>
        /// <param name="source">Matrice de poids source à muter.</param>
        /// <returns>Nouvelle matrice de poids mutée.</returns>
        private int[,] Mutate(int[,] source)
        {
            int[,] mutated = (int[,])source.Clone();
            int mutations = rng.Next(1, 5); // Entre 1 et 4 poids seront modifiés

            for (int i = 0; i < mutations; i++)
            {
                int r = rng.Next(8);
                int c = rng.Next(8);

                // Ajoute un bruit aléatoire entre -10 et +10
                int delta = rng.Next(-10, 11);
                mutated[r, c] += delta;
            }
            return mutated;
        }
    }
}