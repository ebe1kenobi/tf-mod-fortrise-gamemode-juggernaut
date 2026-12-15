using System;
using Microsoft.Xna.Framework;
using Monocle;
using TowerFall;

namespace TFModFortRiseJuggernaut
{
  /// <summary>
  /// Les scores, en haut de l'ecran : les kills faits en Juggernaut par chacun, sur le
  /// but. La couronne marque celui qui l'est en ce moment.
  ///
  /// Couche 3, celle du HUD du jeu, en coordonnees d'ecran ; le milieu est lu sur
  /// WrapMath, que WiderSet porte a 420.
  /// </summary>
  public class JuggernautHud : Entity
  {
    private const int LAYER = 3;

    private readonly JuggernautRoundLogic logic;
    private readonly Subtexture crown;

    public JuggernautHud(JuggernautRoundLogic logic) : base(LAYER)
    {
      this.logic = logic;
      Depth = -100000;
      crown = TFGame.Atlas["versus/crown"];
    }

    public override void Render()
    {
      base.Render();

      float middle = WrapMath.AddWidth.X / 2f;
      int goal = JuggernautRoundLogic.GoalKills;

      int count = 0;
      for (int i = 0; i < TFGame.Players.Length; i++)
      {
        if (TFGame.Players[i])
        {
          count++;
        }
      }

      const float STEP = 30f;
      float x = middle - (count - 1) * STEP / 2f;
      for (int i = 0; i < TFGame.Players.Length; i++)
      {
        if (!TFGame.Players[i] || i >= logic.Progress.Length)
        {
          continue;
        }

        Color color = ArcherData.GetColorA(i, Allegiance.Neutral);
        Draw.OutlineTextCentered(TFGame.Font, $"{logic.Progress[i]}/{goal}", new Vector2(x, 12f), color, 1f);

        if (i == logic.Juggernaut)
        {
          Draw.TextureCentered(crown, new Vector2(x, 4f), Color.White);
        }

        x += STEP;
      }
    }
  }

  /// <summary>
  /// Ce qui se dessine sur le Juggernaut, dans le monde : une couronne qui flotte
  /// au-dessus de sa tete, et, quand son bouclier est brise, une jauge du temps avant
  /// qu'il revienne - les autres savent ainsi combien de temps ils ont pour frapper.
  /// </summary>
  public class JuggernautOverlay : Entity
  {
    private readonly JuggernautRoundLogic logic;
    private readonly Subtexture crown;
    private float phase;

    public JuggernautOverlay(JuggernautRoundLogic logic)
    {
      this.logic = logic;
      Depth = -100000;
      crown = TFGame.Atlas["versus/crown"];
    }

    public override void Update()
    {
      base.Update();
      phase += Engine.TimeMult;
    }

    public override void Render()
    {
      base.Render();

      if (logic.Juggernaut < 0 || Scene is not Level level)
      {
        return;
      }

      Player? player = level.GetPlayer(logic.Juggernaut);
      if (player == null || player.Dead)
      {
        return;
      }

      float bob = (float)Math.Sin(phase * 0.1f) * 1.5f;
      Vector2 at = player.Position + new Vector2(0f, -22f + bob);
      Draw.TextureCentered(crown, at, Color.White);

      if (!player.HasShield)
      {
        float progress = logic.ShieldProgress;
        Draw.Rect(at.X - 8f, at.Y + 5f, 16f, 2f, Color.Black * 0.7f);
        Draw.Rect(at.X - 8f, at.Y + 5f, 16f * progress, 2f, Calc.HexToColor("8FD3FF"));
      }
    }
  }

  /// <summary>"JUGGERNAUT!" qui monte et s'efface au-dessus du nouveau porteur.</summary>
  public class Announce : Entity
  {
    private const float LIFE = 60f;

    private readonly string text;
    private readonly Color color;
    private float age;

    public Announce(Vector2 position, string text, Color color) : base(position)
    {
      this.text = text;
      this.color = color;
      Depth = -100000;
    }

    public override void Update()
    {
      base.Update();
      age += Engine.TimeMult;
      Y -= 0.3f * Engine.TimeMult;
      if (age >= LIFE)
      {
        RemoveSelf();
      }
    }

    public override void Render()
    {
      float alpha = Math.Clamp(1f - (age - LIFE * 0.6f) / (LIFE * 0.4f), 0f, 1f);
      Draw.OutlineTextCentered(TFGame.Font, text, Position, color * alpha, 1f);
    }
  }
}
