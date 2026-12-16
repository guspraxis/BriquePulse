# Ce qu’il te reste à faire

Tout ce qui pouvait être fait dans le code est fait et testé automatiquement. Les étapes ci-dessous demandent **ton compte** (Roblox, GitHub, Windows) : personne d’autre ne peut les faire à ta place. Aucune n’est urgente. Elles sont classées de la plus utile à la moins utile.

Règle d’or : **ne colle jamais un « Client Secret », une clé privée ou un mot de passe dans une discussion, un fichier du dépôt ou une issue.**

---

## 1. Mettre le site en ligne (5 minutes)

Roblox demande une politique de confidentialité et des conditions d’utilisation pour valider une application de connexion.

1. Sur GitHub, ouvre la demande de fusion du dépôt **guspraxis.github.io** (« Site Brique Pulse »).
2. Relis les textes : ce sont des modèles, pas un avis d’avocat. Ils disent ce que fait vraiment l’appli (pas de serveur, données chiffrées sur le PC).
3. Clique sur **Ready for review** puis **Merge**.
4. Après une minute, vérifie que https://guspraxis.github.io/brique-pulse/ s’ouvre.

## 2. Connexion Roblox en un clic pour tout le monde (30 minutes, puis attente de Roblox)

Aujourd’hui, chaque utilisateur doit créer sa propre application OAuth. Avec l’application officielle, il clique juste sur **Connecter**.

1. Va sur Creator Hub › **Credentials** (identifiants) › onglet **OAuth 2.0 Apps** › **Create OAuth App**.
2. Remplis :
   - Nom : `Brique Pulse`. Description : « Affiche les statistiques de tes expériences Roblox sur ton PC Windows. »
   - Site : `https://guspraxis.github.io/brique-pulse/`
   - Politique de confidentialité : `https://guspraxis.github.io/brique-pulse/confidentialite.html`
   - Conditions d’utilisation : `https://guspraxis.github.io/brique-pulse/conditions.html`
   - Adresses de retour (redirect URLs), les trois :
     `http://localhost:49321/brique/`, `http://localhost:49322/brique/`, `http://localhost:49323/brique/`
   - Permission (scope) : **universe.analytics:read** uniquement.
3. Roblox affiche un **Client ID** (des chiffres) et un **Client Secret**. Le Client ID est public. **Le secret ne sert pas à Brique Pulse : ne le copie nulle part.**
4. Envoie-moi seulement le Client ID. Je le mets dans `Onboarding.cs` (`OfficialClient`) et je refais les tests.
5. Demande la validation (review) de l’application dans la même page. Tant qu’elle n’est pas validée, Roblox limite qui peut l’utiliser. Toi, tu peux déjà t’en servir.

## 3. Publier la version 3.2.0 (20 minutes, sur ton PC Windows)

La version installée par `BriqueSetup.exe` dans le dépôt est encore l’ancienne. Il faut la recompiler et la signer avec **ta** clé privée, qui ne quitte jamais ton PC.

1. Installe GitHub CLI : `winget install GitHub.cli`, puis `gh auth login`.
2. Récupère la branche à jour : `git pull`.
3. Dans PowerShell, dans le dossier du projet :
   ```powershell
   ./Publier.ps1 -Cle "D:\Coffre\BriquePulse-prive.xml"
   ```
   Le script lance tous les tests, compile, signe, vérifie la signature et fabrique l’installateur. Il refuse de continuer si un test échoue ou si la clé ne correspond pas.
4. Commite `BriquePulse.exe`, `BriquePulse.sig` et `BriqueSetup.exe`, pousse, puis :
   ```powershell
   ./Publier.ps1 -Cle "D:\Coffre\BriquePulse-prive.xml" -GitHub
   ```
   La publication v3.2.0 apparaît sur GitHub. Les copies déjà installées la proposent dans **Plus › Mises à jour et versions**.

**Tu n’as plus la clé privée ?** Lance `./Publier.ps1 -NouvelleCle "D:\Coffre\BriquePulse-prive.xml"` (hors du dossier du projet), commite le nouveau `ReleaseKey.xml`, puis reprends à l’étape 3. Conséquence honnête : les personnes qui ont l’ancienne version devront réinstaller une fois avec le nouvel installateur, la mise à jour intégrée refusera la nouvelle signature (c’est voulu, c’est ce qui bloque les faux programmes).

Garde une copie de secours de la clé privée hors ligne (clé USB). Sans elle, tu ne peux plus publier de mise à jour automatique.

## 4. Plugin sur le Creator Store (facultatif, 20 minutes)

Aujourd’hui, le plugin s’enregistre depuis l’appli (**Plus › Installer le plugin Roblox Studio**). Le mettre sur le Creator Store permet de l’installer en un clic et de recevoir ses mises à jour.

1. Dans Roblox Studio, ouvre n’importe quelle place. Crée un `Script` dans `ServerStorage`, colle le contenu de `BriqueStudio.lua`, nomme-le `Brique Pulse`.
2. Clic droit sur le script › **Publish as Plugin**. Roblox peut demander de vérifier ton compte.
3. Fiche du plugin (à copier) :
   - Nom : `Brique Pulse : analyses et tunnels`
   - Description :
     > Ajoute en un clic le suivi des événements, tunnels, niveaux, économie et achats de ton jeu avec AnalyticsService, le service officiel de Roblox. Aucune clé, aucun serveur externe : les données restent chez Roblox. Bouton « Détecter dans mes scripts » pour trouver tes codes, bouton « Vérifier l’installation » pour savoir si tout est prêt. Les chiffres s’affichent dans Creator Hub et dans l’application Windows Brique Pulse.
   - Mots-clés : analytics, funnel, economy, events, progression
   - Icône : 512 × 512 px, carré orange sur fond sombre, comme le logo de l’appli (`Brique.ico`). Évite le logo Roblox.
   - Prix : gratuit.
4. Supprime le script de la place après publication.

## 5. Éviter l’écran bleu « Windows a protégé votre ordinateur » (facultatif, payant)

Windows affiche cet avertissement pour tout programme sans **certificat Authenticode**. La signature RSA de Brique Pulse protège les mises à jour, mais Windows ne la connaît pas.

- Sans rien payer : les utilisateurs cliquent sur « Informations complémentaires » puis « Exécuter quand même ». Les notes de version l’expliquent déjà.
- Pour le supprimer : un certificat de signature de code (souvent plus de 100 € par an, avec vérification d’identité). Ça vaut le coup seulement quand l’appli a de vrais utilisateurs. Ne l’achète pas pour l’instant.

## 6. Vérifier avec ton vrai jeu (15 minutes)

Les tests utilisent un faux Roblox. Les vraies réponses peuvent différer sur quelques noms de catégories. Après connexion à ton jeu :

- **Statistiques › Robux** : les sources (passes, produits, Creator Rewards…) ont-elles des noms lisibles ? Si une ligne affiche un nom anglais bizarre, envoie-moi une capture.
- **Plus › Mises à jour et versions › Exporter un diagnostic** : en cas de problème, envoie-moi ce fichier. Il ne contient ni clé, ni jeton, ni chiffres de ton jeu.
- Dans Studio, **Vérifier l’installation** du plugin, puis teste le jeu (F5) : chaque événement envoyé s’affiche dans la sortie avec « Brique Pulse · ».

---

Ce qui est déjà fait et vérifié par les tests automatiques : page Robux (sources, temps réel, valeur DevEx en dollars et en euros), alertes économie et nouveaux joueurs, prévision des objectifs, démarrage avec Windows, diagnostic, vérification du plugin, version 3.2.0 partout, script de publication testé avec une clé jetable à chaque modification.
