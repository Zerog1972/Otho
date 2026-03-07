# Otho

Application Othello en `C#` / `.NET 8` avec interface `WinUI 3`, IA locale `Minimax` et option IA locale via `Ollama`.

## Projets

- `Otho` : application WinUI (interface utilisateur)
- `Otho.Core` : logique du jeu et IA
- `Otho.Tests` : tests unitaires (`xUnit`)

## Prérequis

- SDK `.NET 8`
- Windows 10/11 (pour WinUI)
- Visual Studio 2022 avec workload Windows App SDK
- (Optionnel) `Ollama` local pour jouer avec un LLM

## Build

```bash
dotnet restore
dotnet build
```

## Lancer les tests

```bash
dotnet test Otho.Tests/Otho.Tests.csproj
```

## Exécuter l'application

Depuis Visual Studio : définir `Otho` comme projet de démarrage puis lancer.

## IA Ollama (optionnel)

L’application interroge l’API locale Ollama : `http://127.0.0.1:11434`.

Exemple :

```bash
ollama pull mistral
ollama run mistral
```

Ensuite, dans l’UI, sélectionner `AI: Local Ollama`.

## Entraînement

L’entraînement met à jour les poids en mémoire puis les sauvegarde dans :

- `Documents/OthelloBestWeights.txt`

Aucune mise à jour directe de `OthelloAI.cs` n’est faite.
