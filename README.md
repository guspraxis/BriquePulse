# Brique Pulse 3.2

[Installateur Windows](https://github.com/guspraxis/BriquePulse/releases/latest/download/BriqueSetup.exe) · [Version portable](https://github.com/guspraxis/BriquePulse/releases/latest/download/BriquePulse.exe)

Windows 10 ou 11 avec .NET Framework 4.8 et SQLite système. L’installateur vérifie le programme intégré et le place dans LocalAppData/BriquePulse/v3.2.0. Il crée un raccourci Démarrer et, sur demande, un raccourci Bureau. Il inscrit Brique Pulse dans **Paramètres > Applications installées**. Pour désinstaller, ferme l’application puis choisis **Désinstaller** dans cette liste. La désinstallation retire les raccourcis et les dossiers de version, puis demande si les données de LocalAppData/BriquePulse doivent aussi être supprimées. Si tu les supprimes, la connexion Roblox enregistrée est d’abord révoquée.

## Utiliser ton assistant avec MCP

1. Ouvre un jeu ou la démonstration et choisis **Serveur MCP**.
2. Autorise le partage de ce jeu. Copie le JSON dans la configuration de ton client MCP local. Si ton client affiche des champs séparés, utilise le chemin de l’exécutable comme commande et les deux éléments du tableau args comme arguments.
3. Recharge le client. Demande-lui d’utiliser les outils Pulse ou choisis les demandes **bilan_quotidien** et **impact_version** si ton client gère les prompts MCP.
4. Clique sur **Arrêter le partage** ou quitte ce jeu pour révoquer l’accès. La configuration change à chaque autorisation.

Le serveur utilise JSON-RPC sur les flux standard du processus. Aucun port réseau, aucune dépendance à Codex pour ce mode. Les clients uniquement HTTP ne sont pas pris en charge. Les sept outils lisent le dernier instantané agrégé. Les clients configurés peuvent transmettre ces données à leur fournisseur sans nouvelle demande. Garde le JSON privé. Il contient ton chemin Windows et le code de session. Les notes, le chat, les clés, les identifiants de joueurs et les réponses IA ne sont pas exposés par ces outils.

## Suivi et personnalisation

La barre latérale regroupe l’application en sept rubriques : **Accueil**, **Mon dashboard**, **Statistiques** (engagement, rétention, revenus, Robux, audience, performances, économie, comparaison), **Joueurs** (nouveaux joueurs, parcours, progression, événements, carte du jeu, tests A/B), **Santé du jeu** (Live Monitor, diagnostic, versions), **Objectifs et alertes** et **Assistant IA** (agent de suivi, serveur MCP). Les onglets en haut de chaque rubrique donnent accès à ses pages. Le bouton **Plus** réunit l’ouverture d’un autre jeu, le plein écran, la zone de notification, le plugin Studio et les mises à jour. **Exporter** propose le rapport et le CSV.

Style : fond charbon, une seule couleur d’accent (brique), chiffres en Bahnschrift à chasse fixe, icônes vectorielles. Les listes déroulantes, dates, barres de défilement et infobulles suivent le thème sombre ; le calendrier qui s’ouvre depuis un champ de date reste celui de Windows.

- **Pour bien démarrer** (Accueil) : liste des étapes restantes (autoriser l’accès, installer le plugin, envoyer des événements, fixer un objectif, Discord en option) avec un bouton pour chacune. **Masquer** la retire pour ce jeu.
- **Ce qui a changé depuis la veille** (Accueil) : en phrases simples, les indicateurs principaux qui bougent d’au moins 5 % (1 point pour un taux), les événements en chute ou en hausse et les nouveaux joueurs.
- **Explications** : survole une carte ou le titre d’une courbe pour savoir ce que mesure le chiffre, ta moyenne sur 30 jours et où le comparer à des jeux similaires (Creator Hub).
- L’application **rouvre la dernière page** consultée pour chaque jeu, avec la même période (7 ou 30 jours).
- **Live Monitor** interroge le jeu toutes les 30 secondes et jusqu’à 100 serveurs publics de la place principale environ une fois par minute. Les variations sont nettes. Les événements du plugin affichent la dernière heure publiée pour chaque signal sur 24 heures. Les départs hors grille peuvent manquer.
- **Mon dashboard** permet de nommer plusieurs vues, de choisir les widgets, de déplacer leurs en-têtes en mode édition, de modifier la largeur et de comparer deux courbes normalisées. Les écrans étroits passent en une colonne. F11 active le plein écran. Double-clique sur l’icône dans la zone de notification pour restaurer la fenêtre.
- **Objectifs** compare les dernières mesures aux seuils choisis. Un nouvel objectif sur la même mesure remplace le précédent.
- **Alertes** : tant que l’application est ouverte, même réduite dans la zone de notification, Windows te prévient en cas de chute brutale de joueurs en direct (−30 % face à la médiane de l’heure précédente, à partir de 20 joueurs), de variation quotidienne d’au moins 20 % ou d’objectif atteint. Dans **Objectifs**, tu peux aussi enregistrer l’adresse d’un webhook Discord pour recevoir ces alertes sur un salon. Elle est chiffrée sur le PC. Le message contient le nom du jeu et les chiffres de l’alerte.
- **Heures calmes et résumé Discord** : dans **Objectifs et alertes**, les heures calmes (22 h – 8 h) ne laissent passer que les chutes graves (−50 %). Le résumé quotidien envoie le bilan local sur Discord à partir de 8 h, une fois par jour.
- **Hausses d’erreurs** : **Diagnostic** signale un code d’erreur dont le dernier jour publié atteint au moins le double de sa moyenne des 6 jours précédents (10 erreurs minimum), avec une alerte.
- **Événements** (rubrique Joueurs) analyse les appels `Pulse.Event(player, "Code")` : déclenchements sur 7 jours et évolution face aux 7 jours précédents, joueurs touchés par jour, part des joueurs actifs, nombre moyen par joueur, tendance sur 28 jours, détail jour par jour en cliquant sur une ligne et filtre par nom. Une chute d’au moins 50 % sur la dernière journée (moyenne d’au moins 20 par jour) déclenche une alerte Windows ou Discord. Les **entonnoirs d’événements** se construisent en choisissant des événements dans l’ordre ; ils comptent les joueurs uniques sur 7 jours par étape. C’est une approximation, car Roblox ne donne pas l’ordre des actions de chaque joueur : pour un parcours ordonné exact, utilise `Pulse.Step`. Si l’API Roblox l’accepte, la page liste aussi les autres événements personnalisés envoyés par le jeu. Les données arrivent par jour, avec environ un jour de retard.
- **Valeurs et appareils** : `Pulse.Event(player, "CoinsCollected", 25)` envoie une valeur. Le tableau affiche alors la somme sur 7 jours ; le détail d’un événement donne la valeur par déclenchement, par joueur et la répartition des joueurs par appareil (PC, téléphone, tablette, console).
- **Économie** (rubrique Statistiques) suit `Pulse.Earn(player, "Coins", montant, solde)` et `Pulse.Spend(player, "Coins", montant, solde, "Shop", "EpeeFeu")` via les événements économiques de Roblox : gagné et dépensé sur 7 jours, part dépensée, solde moyen, origine de la monnaie (jeu, boutique, Robux, récompenses…), dépenses par catégorie, objets les plus achetés et conseils d’équilibrage. Trois monnaies au plus sont chargées.
- **Progression** (rubrique Joueurs) suit `Pulse.Level(player, niveau)` (1 à 500, seul le niveau le plus haut de la session est envoyé) : joueurs par niveau, part qui atteint les niveaux 5 et 10, passages les plus difficiles et « mur de difficulté ». La vue **Nouveaux joueurs** se lit comme un entonnoir ; la vue **Tous les joueurs** non, car un joueur avancé n’apparaît qu’à partir de son niveau.
- **Nouveaux joueurs** (rubrique Joueurs) : nouveaux joueurs par jour, part des actifs, retour le lendemain, durée de session des nouveaux face aux habitués et durée de la première session. Ces chiffres viennent de Roblox sans code à ajouter.
- **Robux** (rubrique Statistiques) : Robux gagnés sur 7 jours, d’où ils viennent (produits développeur, passes, abonnements, Creator Rewards, commissions…), solde disponible et en attente, et Robux dépensés heure par heure sur les 24 dernières heures complètes (vérifiés toutes les 5 minutes). La valeur est estimée au taux DevEx standard de 0,0038 $ par Robux, avec l’équivalent en euros du jour (taux BCE), le taux majoré de 0,0054 $ pour certains achats de joueurs américains vérifiés 18+, l’ancien taux de 0,0035 $ et le minimum de 30 000 Robux pour un retrait. Ce sont des estimations : seul Roblox décide des montants versés.
- **Alertes** : en plus des chutes de joueurs, des variations et des objectifs, Brique Pulse prévient quand une monnaie du jeu se déséquilibre (moins de 30 % ou plus de 150 % des gains dépensés sur 7 jours, une fois par semaine) et quand les nouveaux joueurs chutent d’au moins 30 %. Chaque objectif affiche une prévision (« atteint vers le … ») calculée sur la tendance des 14 derniers jours. L’option **Démarrer avec Windows** lance l’appli réduite dans la zone de notification.
- **Exporter un diagnostic** (Plus › Mises à jour et versions) crée un fichier texte pour demander de l’aide : versions, état des chargements et erreurs Roblox, sans clé, jeton, webhook ni chiffre du jeu.
- Les conseils (économie, progression, nouveaux joueurs) sont des repères indicatifs fondés sur des seuils simples : compare surtout tes semaines entre elles.
- **Parcours** affiche pour chaque étape la part conservée depuis l’étape précédente, met en évidence la plus forte perte et donne la conversion totale.
- **Comparer** (rubrique Statistiques) met côte à côte deux périodes de 7, 14 ou 30 jours à partir de l’historique archivé sur ce PC.
- **Heures de pointe** (Live Monitor) : grille jour × heure des joueurs en ligne sur 28 jours, en heure locale, mesurée quand Brique Pulse est ouvert.
- **Recherche rapide** : Ctrl+K ouvre n’importe quelle page ou action en tapant son nom.
- **Rapport** (menu **Exporter**, en haut de l’écran) enregistre une page HTML autonome : indicateurs sur 7 jours, points d’attention, objectifs, tunnels, offres, tests A/B, carte, erreurs et versions. Elle s’ouvre dans le navigateur et s’imprime en PDF. Elle ne contient ni clé ni identifiant de joueur. **Rapport automatique chaque semaine** enregistre ce rapport dans le dossier de ton choix, à la première actualisation de la semaine quand Brique Pulse est ouvert.
- **Versions du jeu** archive les indicateurs journaliers accessibles et propose des dates de première observation. Corrige les dates avec les dates de publication connues. Les comparaisons utilisent sept jours complets de chaque côté.
- **Agent de suivi** détecte les écarts par rapport à la médiane locale et conserve les actions. Une autorisation explicite permet d’envoyer automatiquement un résumé chiffré à Codex jusqu’à une fois par jour UTC par jeu, pendant la session ouverte. Le mode consomme le quota du compte. L’analyse statistique locale fonctionne sans IA. Pour un autre fournisseur, lance le bilan depuis un client MCP compatible.

Les données sont enregistrées par univers et mode dans une base SQLite locale dont les contenus sont chiffrés avec la protection des données de Windows. L’historique conserve jusqu’à 365 jours de mesures et 90 rapports. Les profils et objectifs restent enregistrés. La fermeture de l’application arrête les relevés. Les rapports ne constituent pas une preuve de causalité.

Tableau de bord Windows pour les expériences Roblox.

Entre ton pseudo exact et clique sur **Rechercher**. Choisis tes jeux personnels ou un groupe. **Ouvrir** lance le suivi public. Un jeu privé peut rester invisible dans ces résultats. Retrouve-le via le compte Roblox ou un raccourci de ce PC.

Le suivi interroge Roblox toutes les 30 secondes. Les bilans journaliers dépendent des délais de publication de Roblox. Les exports CSV contiennent les valeurs brutes.

## Connexion guidée

Pour les données privées, choisis **Connecter mon compte Roblox** ou **Stats privées** à côté du jeu. L’application ouvre le bon onglet Roblox et place le guide à droite. À la première utilisation, le guide explique comment enregistrer ton accès personnel en quatre étapes. Les boutons **Copier** fournissent le nom, la permission et le retour. Seul le numéro Client ID doit être recopié depuis Roblox. Ne colle jamais de secret.

Lors des visites suivantes, utilise **Ouvrir** à côté d’un jeu récent ou **Mes jeux autorisés**. La sélection récente est chiffrée sur le PC. Le bouton **Retirer** supprime le raccourci. Les options avancées restent accessibles depuis **Autres options**.

## Assistant Codex

Le bouton **Assistant** utilise [Codex CLI](https://developers.openai.com/codex/cli/) sous Windows. Connecte ton compte depuis le panneau latéral. Chaque question prépare un aperçu des données agrégées, des notes de version et des deux derniers échanges. Vérifie le contenu avant de confirmer l’envoi à OpenAI. Les limites de ton compte s’appliquent. Demande une courbe ou un classement des priorités. Vérifie les conclusions sur le tableau de bord.

La discussion reste dans la session du jeu, même si tu replies le panneau. **Mémoriser sur ce PC** conserve jusqu’à dix échanges chiffrés sous ton compte Windows pour cet univers. Sur un PC partagé, évite cette option. **Effacer** vide cette mémoire, indépendamment de la déconnexion Roblox.

## Connexion OAuth expérimentale

**Connexion en un clic** : si l’application officielle Brique est configurée (constante `OfficialClient` dans Onboarding.cs), **Connecter mon compte Roblox** ouvre directement la page Roblox où l’utilisateur choisit ses jeux et autorise la lecture des statistiques. Seul le Client ID public est intégré, jamais le Client Secret. Déclare dans cette application les trois adresses de retour `http://localhost:49321/brique/`, `http://localhost:49322/brique/` et `http://localhost:49323/brique/` : les deux dernières servent si le premier port est occupé. Tant que Roblox n’a pas validé l’application, elle reste privée et limitée à 10 utilisateurs.

L’accès public et la clé personnelle restent disponibles. Pour le parcours sans clé, le propriétaire doit [enregistrer une application Roblox](https://create.roblox.com/docs/cloud/auth/oauth2-registration) et accepter ses conditions. Le client de bureau utilise PKCE et ne contient aucun secret. Enregistre le retour local de test `http://localhost:49321/brique/` et autorise uniquement `universe.analytics:read`. Déclare le Client ID numérique dans le guide de connexion. La diffusion à des utilisateurs tiers dépend de la validation de Roblox et de la configuration de redirection admise en production.

La liste affiche les univers consentis lorsque Roblox accepte la requête de découverte sans secret. Si elle échoue, utilise un jeu récent, la recherche par pseudo ou le lien Creator Dashboard. Le nom du groupe et la miniature dépendent des données publiques disponibles. Le bouton **Autre jeu** ouvre une deuxième fenêtre. La session de renouvellement est protégée par Windows dans LocalAppData/BriquePulse. **Se déconnecter de Roblox sur ce PC** retire la session locale et demande à Roblox de la révoquer. Tu peux vérifier l’accès restant dans les paramètres Roblox.

## Plugin Studio

1. Enregistre **BriqueStudio.lua** via **Plus › Installer le plugin Roblox Studio** dans le dossier des plugins locaux de Roblox Studio. Redémarre Studio et ouvre ton expérience en édition.
2. Ouvre la barre Brique Pulse. Vérifie les événements déjà présents, indique le tunnel, ses étapes et les codes autorisés, puis valide l’aperçu. **Détecter dans mes scripts** cherche les appels `Pulse.Event`, `Error`, `Offer` et `Purchase` déjà écrits dans ton jeu et ajoute leurs codes à la liste. Le plugin demande la permission de modifier les scripts. Il ajoute uniquement BriquePulse et BriqueStart dans ServerScriptService, sans écrasement. Une opération d’annulation Studio retire ces ajouts. **Vérifier l’installation** contrôle le module, le script de démarrage, le nombre d’appels `Pulse` et signale les codes utilisés mais non déclarés (ignorés en jeu). Pendant un test dans Studio (F5), chaque envoi s’affiche dans la sortie avec « Brique Pulse · ».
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
-- Quand le joueur voit une offre, puis seulement après un achat validé par Roblox
Pulse.Offer(player, "StarterPack")
Pulse.Purchase(player, "StarterPack")
-- Avec une valeur (pièces ramassées, dégâts…)
Pulse.Event(player, "CoinsCollected", 25)
-- Montée de niveau (1 à 500)
Pulse.Level(player, 5)
-- Économie : montant positif, puis solde après l’opération
Pulse.Earn(player, "Coins", 50, solde)
Pulse.Spend(player, "Coins", 200, solde, "Shop", "EpeeFeu")
```

`Pulse.Level`, `Pulse.Earn` et `Pulse.Spend` n’ont pas besoin d’être déclarés dans le plugin. Le type de transaction (5ᵉ argument) vaut `Gameplay` par défaut ; les autres sont `Shop`, `IAP`, `TimedReward`, `Onboarding` et `ContextualPurchase`. Roblox accepte au plus 5 monnaies.

Les achats de passes de jeu et de produits développeur sont aussi suivis automatiquement, sous les noms « Pass 123 » et « Produit 456 » (un achat de produit confirmé peut encore échouer dans ProcessReceipt : la mesure reste indicative). La page **Revenus** affiche la conversion de chaque offre sur 7 jours : joueurs uniques ayant acheté / joueurs uniques ayant vu l’offre. Les noms de produits doivent figurer dans la liste autorisée du plugin. Si Brique Pulse est déjà installé dans ton jeu, le plugin relit tes réglages et propose **Mettre à jour les scripts** : le module est remplacé par la nouvelle version, tes réglages et tes appels Pulse.* restent valables (Ctrl+Z pour annuler).

La carte utilise une grille de 8 × 8 cases. Dans le plugin, règle la taille d’une case et le centre X, Z pour couvrir ta map (par exemple 256, 0, 0 pour 2 048 studs). **Carte du jeu** affiche le détail de chaque case au survol et les zones où les joueurs quittent le plus le jeu. **Tests A/B** indique si l’écart entre A et B est probablement réel (test de proportions, confiance 95 %) ou combien de joueurs il faudrait pour conclure.

Le module mesure la version à l’arrivée, la zone toutes les 60 secondes et la dernière zone connue au départ. La grille couvre X et Z de −256 inclus à 256 exclus. Les autres positions sont ignorées. Les places d’un même univers partagent la grille. Les mesures sont agrégées, peuvent être incomplètes et dépendent des délais de Roblox. Les codes d’erreur sont explicitement signalés par ton jeu. Le module ne lit pas les logs ou le code source des jeux.

## Tests et interprétation

Dans Creator Hub, configure un test Roblox sur la clé texte **PulseVariant**, avec les valeurs A et B. Appelle `Pulse.Variant(player)` seulement quand le joueur rencontre la fonctionnalité, puis applique la variante renvoyée dans ton code. Appelle `Pulse.Success(player)` une fois l’objectif validé. En l’absence de configuration valide, la fonction renvoie A et ne compte aucune exposition. L’application montre les ratios observés sur 7 jours. Elle ne démarre pas d’expérience, ne déclare pas de gagnant et ne remplace pas l’analyse statistique de Roblox.

**Versions du jeu** compare deux semaines autour d’une date. La première observation d’une version dans les FPS n’est pas nécessairement sa date de publication. Corrige la date et ajoute le résumé des changements pour Codex. **Diagnostic** signale les variations d’au moins 20 % face aux sept jours précédents, sans attribuer de cause. Les références de rétention dépendent de la disponibilité de l’API expérimentale Roblox. Les trois cartes du direct sont déplaçables.

## Mises à jour

Au démarrage, le client consulte les publications publiques GitHub. À partir de la v3, **Mises à jour** vérifie les empreintes SHA-256 de GitHub et la signature RSA du programme avec la clé publique intégrée. Chaque version reste dans un dossier distinct sous LocalAppData/BriquePulse. Après une mise à jour, les raccourcis Brique Pulse du menu Démarrer et du Bureau pointent vers la nouvelle version. La signature détachée de Brique Pulse ne fournit pas de certificat Authenticode Windows. Les raccourcis de l’installateur pointent vers sa version.

## Tunnels

Les dix premiers tunnels trouvés sur les sept derniers jours UTC terminés sont affichés si ton jeu enregistre déjà ces événements. La baisse entre deux étapes correspond à une différence d’effectifs. Elle ne permet pas à elle seule d’établir pourquoi les joueurs sont partis. La démo propose deux exemples fictifs.

## Compilation

Sur Windows avec .NET Framework 4.8, lance `./Compiler.ps1` dans PowerShell depuis le dossier du projet. Pour fabriquer ton propre installateur, remplace ReleaseKey.xml par ta clé publique RSA avant compilation, signe le programme avec la clé privée correspondante (RSA PKCS#1 v1.5, SHA-256, signature binaire BriquePulse.sig), puis lance Setup.ps1. La clé privée officielle reste hors du dépôt.

Pour publier une version officielle, lance `./Publier.ps1 -Cle "chemin\hors\du\projet\cle-privee.xml"` : le script vérifie que la version est la même partout, lance les autotests, compile, signe, vérifie la signature et fabrique l’installateur. Ajoute `-GitHub` pour créer la publication avec GitHub CLI. Les étapes à faire de ton côté sont dans [A-FAIRE.md](A-FAIRE.md).

À chaque modification, GitHub Actions compile l’application et l’installateur sous Windows (`Setup.ps1 -SkipVerify`), lance les autotests, puis répète toute la publication avec une clé jetable. Les fichiers produits ne sont pas signés officiellement et servent uniquement aux tests.
