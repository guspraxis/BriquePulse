# Brique Pulse

Tableau de bord Windows pour les expériences Roblox.

Télécharge BriquePulse.exe et lance-le. Le mode démo fonctionne hors connexion. Pour suivre un jeu public, saisis son Universe ID. Pour accéder aux statistiques privées, crée une clé Open Cloud limitée à l’expérience avec la permission `universe.analytics:read`. Saisis-la uniquement dans l’application.

Le suivi interroge Roblox toutes les 30 secondes. Les bilans journaliers dépendent des délais de publication de Roblox. Les exports CSV contiennent les valeurs brutes.

## Compilation

Sur Windows avec .NET Framework 4.8, lance `./Compiler.ps1` dans PowerShell depuis le dossier du projet.
