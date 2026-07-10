# Valorant Priority Tray

Petit utilitaire Windows qui conserve `VALORANT-Win64-Shipping.exe` en priorité
**Supérieure à la normale**.

## Utilisation

1. Lancez `ValorantPriorityTray.exe` une première fois et acceptez l'UAC.
2. L'icône en forme de bouclier apparaît dans la zone de notification.
3. Le démarrage avec Windows est configuré automatiquement pour votre session.

Un clic droit sur l'icône permet de vérifier immédiatement la priorité, d'activer
ou désactiver le démarrage automatique, ou de quitter.

## Comportement vis-à-vis de Vanguard

L'application n'injecte aucun code, n'installe aucun pilote, ne lit ni n'écrit la
mémoire du jeu et ne simule aucune entrée. Elle utilise uniquement les API Windows
`OpenProcess`, `GetPriorityClass` et `SetPriorityClass`, avec les droits minimaux.
Cela réduit fortement la surface d'interaction, mais aucun logiciel tiers ne peut
garantir à lui seul sa compatibilité future avec les règles de Riot/Vanguard.

## Désinstallation

Décochez **Démarrer avec Windows** dans le menu de l'icône, choisissez **Quitter**,
puis supprimez le dossier de l'application.
