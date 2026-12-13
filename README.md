# Brique Pulse 2.0

Tableau de bord Windows pour les expériences Roblox.

Télécharge BriquePulse.exe et lance-le. Le mode démo fonctionne hors connexion. Pour suivre un jeu public, saisis son Universe ID. Pour accéder aux statistiques privées, crée une clé Open Cloud limitée à l’expérience avec la permission `universe.analytics:read`. Saisis-la uniquement dans l’application.

Le suivi interroge Roblox toutes les 30 secondes. Les bilans journaliers dépendent des délais de publication de Roblox. Les exports CSV contiennent les valeurs brutes.

## Connexion guidée

Clique sur **Se connecter sur Roblox**, puis ouvre ton expérience dans le Creator Dashboard. Copie son adresse dans Brique Pulse. Pour les données privées, ouvre la page des clés depuis la deuxième étape et suis les indications. La connexion au navigateur ne transfère aucun cookie dans Brique Pulse.

## Assistant Codex

Le bouton **Assistant** utilise [Codex CLI](https://developers.openai.com/codex/cli/) sous Windows. Connecte ton compte depuis le panneau latéral. Chaque question prépare un aperçu des données agrégées, des notes de version et des deux derniers échanges. Vérifie le contenu avant de confirmer l’envoi à OpenAI. Les limites de ton compte s’appliquent. Demande une courbe ou un classement des priorités. Vérifie les conclusions sur le tableau de bord.

La discussion reste dans la session du jeu, même si tu replies le panneau. **Mémoriser sur ce PC** conserve jusqu’à dix échanges chiffrés sous ton compte Windows pour cet univers. Sur un PC partagé, évite cette option. **Effacer** vide cette mémoire, indépendamment de la déconnexion Roblox.

## Connexion OAuth expérimentale

L’accès public et la clé personnelle restent disponibles. Pour le parcours sans clé, le propriétaire doit [enregistrer une application Roblox](https://create.roblox.com/docs/cloud/auth/oauth2-registration) et accepter ses conditions. Le client de bureau utilise PKCE et ne contient aucun secret. Enregistre le retour local de test `http://localhost:49321/brique/` et autorise uniquement `universe.analytics:read`. Déclare le Client ID numérique dans **Connexion OAuth**. La diffusion à des utilisateurs tiers dépend de la validation de Roblox et de la configuration de redirection admise en production.

La liste affiche les univers consentis lorsque Roblox accepte la requête de découverte sans secret. Si elle échoue, colle un lien Creator Dashboard. Le nom du groupe et la miniature dépendent des données publiques disponibles. Le bouton **Autre jeu** ouvre une deuxième fenêtre. La session de renouvellement est protégée par Windows dans LocalAppData/BriquePulse. **Oublier la session** retire la session locale. Pour révoquer l’accès, utilise aussi les paramètres Roblox.

## Plugin Studio

1. Enregistre **BriqueStudio.lua** via **Plugin Studio** dans le dossier des plugins locaux de Roblox Studio. Redémarre Studio et ouvre ton expérience en édition.
2. Ouvre la barre Brique Pulse. Vérifie les événements déjà présents, indique le tunnel, ses étapes et les codes autorisés, puis valide l’aperçu. Le plugin demande la permission de modifier les scripts. Il ajoute uniquement BriquePulse et BriqueStart dans ServerScriptService, sans écrasement. Une opération d’annulation Studio retire ces ajouts.
3. Relie les événements aux actions réelles dans des scripts serveur. Remplace les exemples par tes libellés, garde les codes fixes et ne transmets ni données personnelles ni secrets. Chaque appel doit avoir un joueur valide. Les événements réels nécessitent un serveur publié. Le plugin ne publie rien.

```lua
local Pulse = require(game.ServerScriptService.BriquePulse)
-- À l’entrée du tutoriel
Pulse.Step(player, 1)
-- Au premier objectif validé, puis à la fin, dans leurs gestionnaires respectifs
Pulse.Step(player, 2)
Pulse.Step(player, 3)
-- Dans les gestionnaires concernés uniquement
Pulse.Event(player, "FirstMission")
Pulse.Error(player, "SyncFailed")
```

Le module mesure la version à l’arrivée, la zone toutes les 60 secondes et la dernière zone connue au départ. La grille couvre X et Z de −256 inclus à 256 exclus. Les autres positions sont ignorées. Les places d’un même univers partagent la grille. Les mesures sont agrégées, peuvent être incomplètes et dépendent des délais de Roblox. Les codes d’erreur sont explicitement signalés par ton jeu. Le module ne lit pas les logs ou le code source des jeux.

## Tests et interprétation

Dans Creator Hub, configure un test Roblox sur la clé texte **PulseVariant**, avec les valeurs A et B. Appelle `Pulse.Variant(player)` seulement quand le joueur rencontre la fonctionnalité, puis applique la variante renvoyée dans ton code. Appelle `Pulse.Success(player)` une fois l’objectif validé. En l’absence de configuration valide, la fonction renvoie A et ne compte aucune exposition. L’application montre les ratios observés sur 7 jours. Elle ne démarre pas d’expérience, ne déclare pas de gagnant et ne remplace pas l’analyse statistique de Roblox.

**Versions du jeu** compare deux semaines autour d’une date. La première observation d’une version dans les FPS n’est pas nécessairement sa date de publication. Corrige la date et ajoute le résumé des changements pour Codex. **Diagnostic** signale les variations d’au moins 20 % face aux sept jours précédents, sans attribuer de cause. Les références de rétention dépendent de la disponibilité de l’API expérimentale Roblox. Les trois cartes du direct sont déplaçables.

## Mises à jour

Au démarrage, le client consulte les publications publiques GitHub. **Mises à jour** propose la dernière version, contrôle son empreinte SHA-256 selon GitHub et l’ouvre dans un dossier de version sous LocalAppData/BriquePulse. L’ancienne copie reste disponible. Utilise le nouveau fichier pour les prochains lancements. Le binaire n’est pas signé.

## Tunnels

Les dix premiers tunnels trouvés sur les sept derniers jours UTC terminés sont affichés si ton jeu enregistre déjà ces événements. La baisse entre deux étapes correspond à une différence d’effectifs. Elle ne permet pas à elle seule d’établir pourquoi les joueurs sont partis. La démo propose deux exemples fictifs.

## Compilation

Sur Windows avec .NET Framework 4.8, lance `./Compiler.ps1` dans PowerShell depuis le dossier du projet.
