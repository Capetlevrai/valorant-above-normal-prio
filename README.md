# Valorant Above Normal Priority

La branche `feature/tray` contient un utilitaire Windows léger qui conserve le
processus de VALORANT en priorité **Supérieure à la normale**, y compris après un
Alt+Tab ou un retour au jeu.

## Installation locale

1. Exécutez `build.ps1` avec PowerShell.
2. Ouvrez `dist\ValorantPriorityTray.exe` et acceptez l'UAC une seule fois.
3. Laissez l'icône en forme de bouclier dans la zone de notification.

L'application crée automatiquement une tâche planifiée à l'ouverture de session.
Les lancements suivants ne demandent donc pas d'intervention. Depuis le menu de
l'icône, vous pouvez vérifier l'état, désactiver le démarrage automatique ou
quitter l'application.

Le poste doit disposer du **.NET Desktop Runtime 8 x64**. Il est déjà présent sur
le poste de développement.

## Surface d'interaction avec Vanguard

L'utilitaire :

- ne s'injecte pas dans le jeu ;
- n'installe aucun pilote et aucun service ;
- ne lit et n'écrit pas la mémoire du jeu ;
- ne simule aucune entrée clavier ou souris ;
- demande uniquement à Windows de lire et définir la classe de priorité du
  processus, avec les droits minimaux.

Cette conception limite volontairement les interactions avec le jeu. Elle ne peut
toutefois pas constituer une garantie officielle de compatibilité future avec
Vanguard ; Riot reste seul décisionnaire de ses règles anticheat.

## Ancienne version

La version Python historique est conservée sur la branche `V1`.
