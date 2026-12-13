# Brique Pulse

Tableau de bord Windows pour les expériences Roblox.

Télécharge BriquePulse.exe et lance-le. Le mode démo fonctionne hors connexion. Pour suivre un jeu public, saisis son Universe ID. Pour accéder aux statistiques privées, crée une clé Open Cloud limitée à l’expérience avec la permission `universe.analytics:read`. Saisis-la uniquement dans l’application.

Le suivi interroge Roblox toutes les 30 secondes. Les bilans journaliers dépendent des délais de publication de Roblox. Les exports CSV contiennent les valeurs brutes.

## Connexion guidée

Clique sur **Se connecter sur Roblox**, puis ouvre ton expérience dans le Creator Dashboard. Copie son adresse dans Brique Pulse. Pour les données privées, ouvre la page des clés depuis la deuxième étape et suis les indications. La connexion au navigateur ne transfère aucun cookie dans Brique Pulse.

## Assistant Codex

Le bouton **Assistant** utilise [Codex CLI](https://developers.openai.com/codex/cli/) sous Windows. Connecte ton compte depuis la fenêtre de chat si nécessaire. Chaque question prépare un aperçu de la demande, des données agrégées disponibles et des deux derniers échanges. Vérifie le contenu avant de confirmer l’envoi à OpenAI. Les limites de ton compte s’appliquent. Ferme la fenêtre pour effacer le contexte de la discussion dans l’application.

## Tunnels

Les dix premiers tunnels trouvés sur les sept derniers jours UTC terminés sont affichés si ton jeu enregistre déjà ces événements. La baisse entre deux étapes correspond à une différence d’effectifs. Elle ne permet pas à elle seule d’établir pourquoi les joueurs sont partis. La démo propose deux exemples fictifs.

## Compilation

Sur Windows avec .NET Framework 4.8, lance `./Compiler.ps1` dans PowerShell depuis le dossier du projet.
