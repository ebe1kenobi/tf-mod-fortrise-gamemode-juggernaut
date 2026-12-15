# Juggernaut

Mode Versus pour TowerFall (FortRise 5), chacun pour soi.

## Règles

- Au début, personne n'est Juggernaut : **le premier kill couronne son auteur**.
- **Qui tue le Juggernaut prend sa place.** S'il meurt sans auteur (suicide, décor), la couronne est vacante et le prochain kill la redonne.
- **Seuls les kills faits en tant que Juggernaut comptent.** Le premier au but (5 par défaut) prend la manche.
- Pouvoirs du Juggernaut :
  - un **bouclier qui se recharge** quelques secondes après avoir été brisé ;
  - un **carquois qui se remplit tout seul**, jusqu'à 3 flèches, une toutes les demi-secondes.
- **Tout le monde réapparaît** au bout de 2 s, sur le point d'apparition le plus éloigné du Juggernaut, avec 1,5 s d'invulnérabilité.
- Coffres et variantes comme d'habitude.

## Réglages

Mode JUGGERNAUT sélectionné sur l'écran des réglages du match : **Y: RULES** (touche S au clavier). Les mêmes réglages sont dans les options du mod.

- Kills pour gagner : 1 à 15.
- Délai de réapparition : 0 à 10 s.
- Recharge du bouclier : 1 à 15 s.

## Affichage

- En haut : `kills/but` de chaque joueur dans sa couleur, avec une couronne sur le Juggernaut.
- Au-dessus du Juggernaut : une couronne. Quand son bouclier est brisé, une jauge bleue montre son retour.
- « JUGGERNAUT! » s'affiche au passage de la couronne.

## Compiler / déployer

Depuis PowerShell uniquement :

```
dotnet build VSCode
cmd /c 'set "NoDefaultCurrentDirectoryInExePath=" && cd /d D:\__dev\code\tf-mod-fortrise-gamemode-juggernaut\script && .\release_deploy.bat'
```
