# Brique Pulse 3.2 • préparation de la connexion par compte

La connexion par compte dépend de l’activation de l’application auprès de Roblox. Les liens ci-dessous pointent vers la dernière version publiée.

[Installateur Windows](https://github.com/guspraxis/BriquePulse/releases/latest/download/BriqueSetup.exe) · [Version portable](https://github.com/guspraxis/BriquePulse/releases/latest/download/BriquePulse.exe)

Windows 10 ou 11 avec .NET Framework 4.8 et SQLite système. L’installateur vérifie le programme intégré et le place dans LocalAppData/BriquePulse/v3.1.0. Il crée un raccourci Démarrer et, sur demande, un raccourci Bureau. Pour désinstaller, ferme l’application, retire les raccourcis et le dossier de version. Les données restent dans LocalAppData/BriquePulse. Conserve ce dossier si tu veux retrouver les rapports.

## Utiliser ton assistant avec MCP

1. Ouvre un jeu ou la démonstration et choisis **Serveur MCP**.
2. Autorise le partage de ce jeu. Copie le JSON dans la configuration de ton client MCP local. Si ton client affiche des champs séparés, utilise le chemin de l’exécutable comme commande et les deux éléments du tableau args comme arguments.
3. Recharge le client. Demande-lui d’utiliser les outils Pulse ou choisis les demandes **bilan_quotidien** et **impact_version** si ton client gère les prompts MCP.
4. Clique sur **Arrêter le partage** ou quitte ce jeu pour révoquer l’accès. La configuration change à chaque autorisation.

Le serveur utilise JSON-RPC sur les flux standard du processus. Aucun port réseau, aucune dépendance à Codex pour ce mode. Les clients uniquement HTTP ne sont pas pris en charge. Les sept outils lisent le dernier instantané agrégé. Les clients configurés peuvent transmettre ces données à leur fournisseur sans nouvelle demande. Garde le JSON privé. Il contient ton chemin Windows et le code de session. Les notes, le chat, les clés, les identifiants de joueurs et les réponses IA ne sont pas exposés par ces outils.

## Suivi et personnalisation

- **Live Monitor** interroge le jeu toutes les 30 secondes et jusqu’à 100 serveurs publics de la place principale environ une fois par minute. Les variations sont nettes. Les événements du plugin affichent la dernière heure publiée pour chaque signal sur 24 heures. Les départs hors grille peuvent manquer.
- **Mon dashboard** permet de nommer plusieurs vues, de choisir les widgets, de déplacer leurs en-têtes en mode édition, de modifier la largeur et de comparer deux courbes normalisées. Les écrans étroits passent en une colonne. F11 active le plein écran. Double-clique sur l’icône dans la zone de notification pour restaurer la fenêtre.
- **Objectifs** compare les dernières mesures aux seuils choisis. Un nouvel objectif sur la même mesure remplace le précédent.
- **Versions du jeu** archive les indicateurs journaliers accessibles et propose des dates de première observation. Corrige les dates avec les dates de publication connues. Les comparaisons utilisent sept jours complets de chaque côté.
- **Agent de suivi** détecte les écarts par rapport à la médiane locale et conserve les actions. Une autorisation explicite permet d’envoyer automatiquement un résumé chiffré à Codex jusqu’à une fois par jour UTC par jeu, pendant la session ouverte. Le mode consomme le quota du compte. L’analyse statistique locale fonctionne sans IA. Pour un autre fournisseur, lance le bilan depuis un client MCP compatible.

Les données sont enregistrées par univers et mode dans une base SQLite locale dont les contenus sont chiffrés avec la protection des données de Windows. L’historique conserve jusqu’à 365 jours de mesures et 90 rapports. Les profils et objectifs restent enregistrés. La fermeture de l’application arrête les relevés. Les rapports ne constituent pas une preuve de causalité.

Tableau de bord Windows pour les expériences Roblox.

Entre ton pseudo exact et clique sur **Rechercher**. Choisis tes jeux personnels ou un groupe. **Ouvrir** lance le suivi public. Un jeu privé peut rester invisible dans ces résultats. Retrouve-le via le compte Roblox ou un raccourci de ce PC.

Le suivi interroge Roblox toutes les 30 secondes. Les bilans journaliers dépendent des délais de publication de Roblox. Les exports CSV contiennent les valeurs brutes.

## Connexion guidée

Depuis l’accueil ou la barre latérale, ouvre **Comptes Roblox**. Suivre un profil public permet de le retrouver sans ressaisir son pseudo. Ce suivi ne prouve pas l’identité du joueur et ne donne aucun droit sur ses données privées.

Dans une version configurée, clique sur **Lier mon compte Roblox**, puis **Continuer sur Roblox**. Vérifie le nom de l’application, le profil et les jeux que tu autorises sur Roblox. Une fois la demande validée, Brique Pulse affiche ton compte et les jeux accessibles. Les prochains lancements vérifient la session mémorisée. Les utilisateurs n’ont pas à créer d’application. Si la connexion est indisponible, la recherche publique reste utilisable.

## Assistant Codex

Le bouton **Assistant** utilise [Codex CLI](https://developers.openai.com/codex/cli/) sous Windows. Connecte ton compte depuis le panneau latéral. Chaque question prépare un aperçu des données agrégées, des notes de version et des deux derniers échanges. Vérifie le contenu avant de confirmer l’envoi à OpenAI. Les limites de ton compte s’appliquent. Demande une courbe ou un classement des priorités. Vérifie les conclusions sur le tableau de bord.

La discussion reste dans la session du jeu, même si tu replies le panneau. **Mémoriser sur ce PC** conserve jusqu’à dix échanges chiffrés sous ton compte Windows pour cet univers. Sur un PC partagé, évite cette option. **Effacer** vide cette mémoire, indépendamment de la déconnexion Roblox.

## Connexion OAuth expérimentale

L’éditeur enregistre une seule application auprès de [Roblox](https://create.roblox.com/docs/cloud/auth/oauth2-registration) avec les permissions openid, profile et universe.analytics:read pour le parcours PKCE. Adresse de retour locale de test : http://localhost:49321/brique/ . Avant compilation, placer uniquement le numéro Client ID public de cette application dans RobloxClient.txt à côté de Compiler.ps1. Aucun secret ne doit être inclus. Sans identifiant configuré, la connexion commune reste en attente. L’accès public à grande échelle dépend de la validation de Roblox et de la redirection admise en production.

Le panneau permet de changer de compte, de consulter les jeux accessibles, d’actualiser les autorisations et de déconnecter un compte du PC. Les historiques et les conversations des comptes autorisés sont séparés par compte et univers. La déconnexion ne supprime pas les historiques. Les sessions sont protégées par Windows. Les jeux privés disponibles dépendent des autorisations et de la réponse de Roblox. Si la liste autorisée est indisponible, l’application essaie les jeux publics du profil et les raccourcis récents. Pour révoquer un accès, utilise les paramètres du compte Roblox.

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

Au démarrage, le client consulte les publications publiques GitHub. À partir de la v3, **Mises à jour** vérifie les empreintes SHA-256 de GitHub et la signature RSA du programme avec la clé publique intégrée. Chaque version reste dans un dossier distinct sous LocalAppData/BriquePulse. La signature détachée de Brique Pulse ne fournit pas de certificat Authenticode Windows. Les raccourcis de l’installateur pointent vers sa version.

## Tunnels

Les dix premiers tunnels trouvés sur les sept derniers jours UTC terminés sont affichés si ton jeu enregistre déjà ces événements. La baisse entre deux étapes correspond à une différence d’effectifs. Elle ne permet pas à elle seule d’établir pourquoi les joueurs sont partis. La démo propose deux exemples fictifs.

## Compilation

Sur Windows avec .NET Framework 4.8, lance `./Compiler.ps1` dans PowerShell depuis le dossier du projet. Pour fabriquer ton propre installateur, remplace ReleaseKey.xml par ta clé publique RSA avant compilation, signe le programme avec la clé privée correspondante (RSA PKCS#1 v1.5, SHA-256, signature binaire BriquePulse.sig), puis lance Setup.ps1. La clé privée officielle reste hors du dépôt.
