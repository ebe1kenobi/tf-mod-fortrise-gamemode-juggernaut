using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Monocle;
using TowerFall;

namespace TFModFortRiseJuggernaut
{
  /// <summary>
  /// Une manche de Juggernaut.
  ///
  /// **Le titre passe par le kill.** Personne n'est Juggernaut au depart : le premier
  /// kill de la manche couronne son auteur. Ensuite, qui tue le Juggernaut prend sa
  /// place. S'il meurt sans auteur - suicide, decor, sa propre bombe - la couronne est
  /// vacante et le prochain kill, quel qu'il soit, la redonne.
  ///
  /// **Seuls les kills du Juggernaut comptent.** Tuer quelqu'un d'autre ne rapporte
  /// rien a un simple archer : il n'y a qu'une chose a faire, abattre le Juggernaut. Et
  /// le Juggernaut, lui, doit enchainer les kills avant de se faire renverser. Le
  /// premier au but prend la manche.
  ///
  /// **Ses pouvoirs** : un bouclier qui revient quelques secondes apres avoir ete
  /// brise, et un carquois qui se remplit tout seul. Assez pour tenir tete a tous,
  /// pas assez pour etre intouchable a plusieurs.
  ///
  /// **Tout le monde revient.** Un archer tombe reapparait au bout de deux secondes,
  /// sur l'apparition la plus eloignee du Juggernaut : sans cela le Juggernaut finirait
  /// seul, sans personne a tuer.
  /// </summary>
  public class JuggernautRoundLogic : RoundLogic
  {
    /// <summary>Le carquois du Juggernaut est remis a ce niveau, fleche par fleche.</summary>
    private const int REFILL_TO = 3;

    /// <summary>Images entre deux fleches rendues au Juggernaut.</summary>
    private const float REFILL_EVERY = 30f;

    /// <summary>Images d'invulnerabilite a la reapparition : on ne se fait pas cueillir en arrivant.</summary>
    private const float SPAWN_GUARD = 90f;

    private static int Goal => Math.Clamp(TFModFortRiseJuggernautModule.Settings.killsToWin, 1, 15);

    private static float RespawnFrames =>
        Math.Clamp(TFModFortRiseJuggernautModule.Settings.respawnTenths, 0, 100) * 6f;

    private static float ShieldFrames =>
        Math.Clamp(TFModFortRiseJuggernautModule.Settings.shieldSeconds, 1, 15) * 60f;

    private readonly float[] reviveIn;
    private readonly Random rng = new();

    private float shieldDownFor;
    private float refillIn;
    private int winner = -1;
    private bool done;

    /// <summary>Index du Juggernaut, -1 si la couronne est vacante.</summary>
    public int Juggernaut { get; private set; } = -1;

    /// <summary>Kills faits en tant que Juggernaut, par joueur.</summary>
    public int[] Progress { get; }

    public static int GoalKills => Goal;

    /// <summary>Sans miasma : la manche finit au score.</summary>
    public JuggernautRoundLogic(Session session) : base(session, false)
    {
      reviveIn = new float[TFGame.Players.Length];
      Progress = new int[TFGame.Players.Length];
    }

    public override void OnLevelLoadFinish()
    {
      base.OnLevelLoadFinish();

      Array.Fill(reviveIn, -1f);
      Array.Clear(Progress);
      Juggernaut = -1;
      winner = -1;
      done = false;

      try
      {
        Level level = Session.CurrentLevel;
        level.Add(new VersusStart(Session));
        Players = SpawnAll(level);
        SpawnTreasureChestsVersus();
        level.Add(new JuggernautHud(this));
        level.Add(new JuggernautOverlay(this));
      }
      catch (Exception e)
      {
        Logger.Error("JuggernautRoundLogic.OnLevelLoadFinish: " + e);
      }
    }

    public override void OnUpdate()
    {
      base.OnUpdate();

      if (done)
      {
        return;
      }

      try
      {
        Level level = Session.CurrentLevel;

        if (winner >= 0)
        {
          done = true;
          AddScore(winner, 1);
          Logger.Info($"[Juggernaut] P{winner + 1} prend la manche ({Progress[winner]} kills)");
          Session.EndRound();
          return;
        }

        Revive(level);
        Empower(level);
      }
      catch (Exception e)
      {
        Logger.Error("JuggernautRoundLogic.OnUpdate: " + e);
      }
    }

    public override void OnPlayerDeath(Player player, PlayerCorpse corpse, int playerIndex,
        DeathCause cause, Vector2 position, int killerIndex)
    {
      base.OnPlayerDeath(player, corpse, playerIndex, cause, position, killerIndex);

      if (done)
      {
        return;
      }

      if (playerIndex >= 0 && playerIndex < reviveIn.Length)
      {
        reviveIn[playerIndex] = RespawnFrames;
      }

      bool realKill = killerIndex >= 0 && killerIndex < Progress.Length && killerIndex != playerIndex;

      if (!realKill)
      {
        // Mort sans auteur : si c'etait le Juggernaut, la couronne est vacante.
        if (playerIndex == Juggernaut)
        {
          Juggernaut = -1;
          Logger.Info($"[Juggernaut] P{playerIndex + 1} tombe seul : couronne vacante");
        }

        return;
      }

      if (playerIndex == Juggernaut || Juggernaut < 0)
      {
        // Le tueur du Juggernaut - ou l'auteur du premier kill - prend la couronne. Ce
        // kill-la ne marque pas : on ne marque qu'une fois couronne.
        Crown(killerIndex);
        return;
      }

      if (killerIndex == Juggernaut)
      {
        Progress[killerIndex]++;
        Logger.Info($"[Juggernaut] P{killerIndex + 1} : {Progress[killerIndex]}/{Goal}");
        if (Progress[killerIndex] >= Goal)
        {
          // La fin se joue a l'image suivante, dans OnUpdate : on est ici au milieu de
          // la mort d'un archer, trop tot pour tourner la page.
          winner = killerIndex;
        }
      }
    }

    private void Crown(int index)
    {
      Juggernaut = index;
      shieldDownFor = ShieldFrames;
      refillIn = 0f;

      Level level = Session.CurrentLevel;
      Player? player = level.GetPlayer(index);
      if (player != null && !player.Dead)
      {
        player.HasShield = true;
        level.Add(new Announce(player.Position + new Vector2(0f, -24f), "JUGGERNAUT!",
            ArcherData.GetColorA(index, Allegiance.Neutral)));
      }

      Sounds.sfx_multiCrownEarned.Play(160f, 1f);
      Logger.Info($"[Juggernaut] P{index + 1} est le Juggernaut");
    }

    /// <summary>Bouclier qui revient, carquois qui se remplit.</summary>
    private void Empower(Level level)
    {
      if (Juggernaut < 0)
      {
        return;
      }

      Player? player = level.GetPlayer(Juggernaut);
      if (player == null || player.Dead)
      {
        return;
      }

      if (player.HasShield)
      {
        shieldDownFor = 0f;
      }
      else
      {
        shieldDownFor += Engine.TimeMult;
        if (shieldDownFor >= ShieldFrames)
        {
          player.HasShield = true;
          shieldDownFor = 0f;
        }
      }

      if (player.Arrows.Count >= REFILL_TO)
      {
        refillIn = REFILL_EVERY;
        return;
      }

      refillIn -= Engine.TimeMult;
      if (refillIn <= 0f && player.Arrows.CanAddArrow(ArrowTypes.Normal))
      {
        player.Arrows.AddArrows(ArrowTypes.Normal);
        refillIn = REFILL_EVERY;
      }
    }

    /// <summary>Avancement du retour du bouclier, de 0 a 1 (pour le HUD).</summary>
    public float ShieldProgress => Math.Clamp(shieldDownFor / ShieldFrames, 0f, 1f);

    // ---------------------------------------------------------------- apparitions

    private int SpawnAll(Level level)
    {
      List<Vector2> points = Points(level);
      Shuffle(points);

      int spawned = 0;
      for (int i = 0; i < TFGame.Players.Length; i++)
      {
        if (!Session.ShouldSpawn(i))
        {
          continue;
        }

        Vector2 at = points[spawned % points.Count] + Vector2.UnitY * 2f;
        try
        {
          level.Add(new Player(i, at, Allegiance.Neutral, Allegiance.Neutral,
              Session.GetPlayerInventory(i), Session.GetSpawnHatState(i), true, true, true));
          spawned++;
        }
        catch (Exception e)
        {
          Logger.Error($"SpawnAll({i}): " + e.Message);
        }
      }

      return spawned;
    }

    private void Revive(Level level)
    {
      for (int i = 0; i < reviveIn.Length; i++)
      {
        if (reviveIn[i] < 0f)
        {
          continue;
        }

        reviveIn[i] -= Engine.TimeMult;
        if (reviveIn[i] > 0f)
        {
          continue;
        }

        reviveIn[i] = -1f;
        if (!TFGame.Players[i] || level.GetPlayer(i) != null)
        {
          continue;
        }

        try
        {
          Vector2 at = FarthestFromThreat(level, i) + Vector2.UnitY * 2f;
          // flash A FAUX, et c'est vital. Player(..., flash: true) appelle Flash() SANS
          // duree : l'archer clignote jusqu'a ce qu'on l'arrete, et un archer qui
          // clignote ne peut pas etre blesse (CanHurt). En debut de manche, c'est
          // VersusStart qui l'arrete au FIGHT ; en pleine manche personne ne le fait,
          // et l'archer revenu etait invincible pour de bon. On lui donne a la place
          // une protection de reapparition BORNEE.
          var player = new Player(i, at, Allegiance.Neutral, Allegiance.Neutral,
              Session.GetPlayerInventory(i), Session.GetSpawnHatState(i), false, false, true);
          player.Flash((int)SPAWN_GUARD);
          level.Add(player);
          // Le jeu ne lance le compte a rebours de l'etiquette du nom qu'a l'intro de la
          // manche (VersusStart) : sans cet appel, un archer recree en pleine manche
          // garde son nom au-dessus de la tete jusqu'a la fin.
          player.Indicator?.OnIntroStart(true);

          // Un Juggernaut mort avec la couronne - tue par une fleche partie avant sa
          // chute, par exemple - revient avec ses pouvoirs.
          if (i == Juggernaut)
          {
            player.HasShield = true;
          }
        }
        catch (Exception e)
        {
          Logger.Error($"Revive({i}): " + e.Message);
        }
      }
    }

    /// <summary>
    /// L'apparition la plus loin du Juggernaut (ou, sans Juggernaut, de l'archer vivant
    /// le plus proche) : on ne renait pas sous ses fleches.
    /// </summary>
    private Vector2 FarthestFromThreat(Level level, int self)
    {
      List<Vector2> points = Points(level);
      var threats = new List<Vector2>();

      Player? jugg = Juggernaut >= 0 && Juggernaut != self ? level.GetPlayer(Juggernaut) : null;
      if (jugg != null && !jugg.Dead)
      {
        threats.Add(jugg.Position);
      }
      else
      {
        foreach (Entity entity in level[GameTags.Player])
        {
          if (entity is Player other && !other.Dead && other.PlayerIndex != self)
          {
            threats.Add(other.Position);
          }
        }
      }

      if (threats.Count == 0)
      {
        return points[rng.Next(points.Count)];
      }

      Vector2 best = points[0];
      float bestScore = -1f;
      foreach (Vector2 point in points)
      {
        float score = float.MaxValue;
        foreach (Vector2 threat in threats)
        {
          score = Math.Min(score, WrapMath.WrapDistanceSquared(point, threat));
        }

        if (score > bestScore)
        {
          bestScore = score;
          best = point;
        }
      }

      return best;
    }

    private static List<Vector2> Points(Level level)
    {
      var points = new List<Vector2>();
      foreach (string tag in new[] { "PlayerSpawn", "TeamSpawn", "TeamSpawnA", "TeamSpawnB" })
      {
        try
        {
          foreach (Vector2 point in level.GetXMLPositions(tag))
          {
            if (!points.Contains(point))
            {
              points.Add(point);
            }
          }
        }
        catch (Exception)
        {
          // Une marque que cette salle ne declare pas.
        }
      }

      if (points.Count == 0)
      {
        points.Add(new Vector2(WrapMath.AddWidth.X / 2f, 120f));
      }

      return points;
    }

    private void Shuffle(List<Vector2> list)
    {
      for (int i = list.Count - 1; i > 0; i--)
      {
        int j = rng.Next(i + 1);
        (list[i], list[j]) = (list[j], list[i]);
      }
    }
  }
}
