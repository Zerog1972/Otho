# Otho

Application Othello en `C#` / `.NET 9` avec interface `Avalonia UI`, IA locale `Minimax` et option IA locale via `Ollama`.

## Projets

- `Otho` : application Avalonia UI (interface utilisateur)
- `Otho.Core` : logique du jeu et IA
- `Otho.Tests` : tests unitaires (`xUnit`)

## Prérequis

- SDK `.NET 9`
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

```bash
dotnet run --project Otho/Otho.csproj
```

## IA Ollama (optionnel)

L’application interroge l’API locale Ollama : `http://127.0.0.1:11434`.

Exemple :

```bash
ollama pull qwen2.5:14b-instruct
ollama run qwen2.5:14b-instruct
```

Ensuite, dans l’UI, sélectionner `AI: Local Ollama`.

## Modes de jeu

- **2 Players** : deux joueurs humains
- **1 Player (Play as Black)** : humain contre IA (Noir)
- **1 Player (Play as White)** : humain contre IA (Blanc)

## Entraînement

L'entraînement utilise un algorithme génétique simple pour optimiser les poids de l'IA Minimax.
Cliquer sur "Train AI" depuis l'interface pour lancer 100 parties d'entraînement.

Les poids optimisés sont conservés en mémoire pour la session en cours.
