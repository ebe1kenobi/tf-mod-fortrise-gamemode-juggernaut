using FortRise;
using HarmonyLib;
using Microsoft.Xna.Framework;
using Monocle;
using TowerFall;

namespace TFModFortRiseJuggernaut
{
  /// <summary>
  /// Ouvre les reglages de manche avec Y, quand JUGGERNAUT est le mode choisi.
  ///
  /// Meme mecanique que dans les mods CTF, survie, chat et handicap, libelle "Y: RULES"
  /// au meme endroit sous le bouton.
  /// </summary>
  public class MyVersusModeButton : IHookable
  {
    public static void Load(IHarmony harmony)
    {
      harmony.Patch(
          AccessTools.DeclaredMethod(typeof(VersusModeButton), nameof(VersusModeButton.Update)),
          prefix: new HarmonyMethod(typeof(MyVersusModeButton), nameof(Update_patch)));

      harmony.Patch(
          AccessTools.DeclaredMethod(typeof(VersusModeButton), nameof(VersusModeButton.Render)),
          postfix: new HarmonyMethod(typeof(MyVersusModeButton), nameof(Render_patch)));

      // Tant que la popup est ouverte on ne lance pas le match : la scene du menu
      // serait remplacee sans que la popup soit fermee.
      harmony.Patch(
          AccessTools.DeclaredMethod(typeof(VersusMapButton), nameof(VersusMapButton.OnConfirm)),
          prefix: new HarmonyMethod(typeof(MyVersusModeButton), nameof(MapConfirm_patch)));
    }

    /// <summary>
    /// FortRise attribue au mode une valeur de Modes : on compare dessus plutot que sur
    /// un nom.
    /// </summary>
    private static bool IsJuggernaut(MatchSettings settings)
    {
      return settings != null
          && JuggernautMode.Entry != null
          && settings.Mode == JuggernautMode.Entry.Modes;
    }

    private static bool MapConfirm_patch()
    {
      return !UIVersusJuggernautPopup.IsOpen;
    }

    private static bool AnyPlayerArrowsPressed()
    {
      for (int i = 0; i < TFGame.PlayerInputs.Length; i++)
      {
        PlayerInput input = TFGame.PlayerInputs[i];

        if (input != null && input.GetState().ArrowsPressed)
        {
          return true;
        }
      }

      return false;
    }

    public static bool Update_patch(VersusModeButton __instance)
    {
      if (!IsJuggernaut(MainMenu.VersusMatchSettings))
      {
        return true;
      }

      if (__instance.Selected && !UIVersusJuggernautPopup.IsOpen && AnyPlayerArrowsPressed())
      {
        if (__instance.Scene != null)
        {
          Sounds.ui_click.Play(160f, 1f);
          __instance.Scene.Add(new UIVersusJuggernautPopup(__instance));
        }

        return false;
      }

      return true;
    }

    public static void Render_patch(VersusModeButton __instance)
    {
      if (!__instance.Selected || UIVersusJuggernautPopup.IsOpen)
      {
        return;
      }

      if (!IsJuggernaut(MainMenu.VersusMatchSettings))
      {
        return;
      }

      Draw.OutlineTextCentered(TFGame.Font, "Y: RULES",
          __instance.Position + new Vector2(0f, 22f), Calc.HexToColor("FFEC5E"), 1f);
    }
  }
}
