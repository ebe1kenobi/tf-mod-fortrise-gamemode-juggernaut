using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Monocle;
using TowerFall;

namespace TFModFortRiseJuggernaut
{
  /// <summary>
  /// Les reglages de manche, ouverts avec Y depuis le bouton de mode.
  ///
  /// Meme geste et meme dessin que dans les autres modes du depot (CTF, survie, chat,
  /// handicap, Pillage) : un geste appris une fois doit marcher partout. Ces reglages
  /// existent aussi dans les options du mod, mais c'est juste avant de lancer, selon le
  /// nombre de joueurs, qu'on a envie d'en changer.
  /// </summary>
  public class UIVersusJuggernautPopup : Entity
  {
    private readonly BorderButton ownerButton;

    private int row;

    public static UIVersusJuggernautPopup? Current;

    public static bool IsOpen => Current != null && Current.Scene == Engine.Instance.Scene;

    public UIVersusJuggernautPopup(BorderButton ownerButton)
    {
      this.ownerButton = ownerButton;
      Position = new Vector2(160f, 120f);
    }

    public override void Added()
    {
      base.Added();
      Current = this;

      if (ownerButton != null)
      {
        ownerButton.Selected = false;
      }

      // Bloque le menu derriere : sans cela Retour reviendrait a l'ecran precedent et
      // Start lancerait le match pendant qu'on regle.
      if (Scene is MainMenu menu)
      {
        menu.CanAct = false;
      }

      Sounds.ui_pause.Play(160f);
    }

    public override void Removed()
    {
      base.Removed();

      TFModFortRiseJuggernautModule.SaveSettingsNow();

      if (Current == this)
      {
        Current = null;
      }

      Sounds.ui_unpause.Play(160f);
      MenuInput.Clear();

      if (Scene is MainMenu menu)
      {
        menu.CanAct = true;
      }

      if (ownerButton != null)
      {
        ownerButton.Selected = true;
      }
    }

    /// <summary>Une ligne : son libelle, sa valeur lue, et de quoi la changer.</summary>
    private sealed class Row
    {
      public string Title = "";
      public string Hint = "";
      public Func<string> Read = () => "";
      public Action<int> Nudge = _ => { };
    }

    private static List<Row> Rows()
    {
      var s = TFModFortRiseJuggernautModule.Settings;

      return new List<Row>
      {
        new Row
        {
          Title = "KILLS TO WIN",
          Hint = "ONLY KILLS MADE AS THE JUGGERNAUT COUNT",
          Read = () => s.killsToWin.ToString(),
          Nudge = (step) => s.killsToWin = Math.Clamp(s.killsToWin + step, 1, 15),
        },
        new Row
        {
          Title = "RESPAWN DELAY",
          Hint = "SECONDS BEFORE A FALLEN ARCHER COMES BACK",
          Read = () => (s.respawnTenths / 10f).ToString("0.0", System.Globalization.CultureInfo.InvariantCulture) + "S",
          Nudge = (step) => s.respawnTenths = Math.Clamp(s.respawnTenths + step * 5, 0, 100),
        },
        new Row
        {
          Title = "SHIELD RECHARGE",
          Hint = "SECONDS BEFORE THE JUGGERNAUT SHIELD COMES BACK",
          Read = () => s.shieldSeconds + "S",
          Nudge = (step) => s.shieldSeconds = Math.Clamp(s.shieldSeconds + step, 1, 15),
        },
      };
    }

    public override void Update()
    {
      base.Update();
      MenuInput.Update();

      List<Row> rows = Rows();

      if (MenuInput.Down)
      {
        row = (row + 1) % rows.Count;
        Sounds.ui_move1.Play(160f, 1f);
        return;
      }

      if (MenuInput.Up)
      {
        row = (row - 1 + rows.Count) % rows.Count;
        Sounds.ui_move1.Play(160f, 1f);
        return;
      }

      if (MenuInput.Left)
      {
        rows[row].Nudge(-1);
        Sounds.ui_click.Play(160f, 1f);
        return;
      }

      if (MenuInput.Right)
      {
        rows[row].Nudge(1);
        Sounds.ui_click.Play(160f, 1f);
        return;
      }

      if (MenuInput.Confirm || MenuInput.Back)
      {
        RemoveSelf();
      }
    }

    public override void Render()
    {
      Draw.Rect(0, 0, 320, 240, Color.Black * 0.8f);

      List<Row> rows = Rows();

      Draw.OutlineTextCentered(TFGame.Font, "JUGGERNAUT", new Vector2(160f, 24f), Calc.HexToColor("FF9A3C"), 2f);
      Draw.TextCentered(TFGame.Font, "UP/DOWN: PICK   LEFT/RIGHT: CHANGE", new Vector2(160f, 44f), Color.Gray);

      for (int i = 0; i < rows.Count; i++)
      {
        Row entry = rows[i];
        bool here = i == row;
        float y = 84f + i * 32f;

        Color color = here ? Calc.HexToColor("FFEC5E") : Color.White;

        Draw.TextCentered(TFGame.Font, entry.Title, new Vector2(110f, y), color);
        Draw.TextCentered(TFGame.Font, entry.Read(), new Vector2(240f, y), color);

        if (here)
        {
          Draw.TextCentered(TFGame.Font, ">", new Vector2(30f, y), color);
          Draw.TextCentered(TFGame.Font, entry.Hint, new Vector2(160f, y + 12f), Color.Gray);
        }
      }

      Draw.TextCentered(TFGame.Font, "A/B: CLOSE", new Vector2(160f, 210f), Color.Gray);
    }
  }
}
