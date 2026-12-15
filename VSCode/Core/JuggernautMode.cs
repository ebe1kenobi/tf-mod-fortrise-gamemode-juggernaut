using FortRise;
using Microsoft.Xna.Framework;
using Monocle;
using TowerFall;

namespace TFModFortRiseJuggernaut
{
  /// <summary>
  /// Le mode JUGGERNAUT, chacun pour soi.
  /// </summary>
  public class JuggernautMode : IVersusGameMode, IRegisterable
  {
    private static ISubtextureEntry icon = null!;

    public static IVersusGameModeEntry Entry { get; private set; } = null!;

    public string Name => "Juggernaut";
    public Color NameColor => Calc.HexToColor("FF9A3C");
    public ISubtextureEntry Icon => icon;
    public bool IsTeamMode => false;

    public static void Register(IModContent content, IModRegistry registry)
    {
      icon = registry.Subtextures.RegisterTexture(
          content.Root.GetRelativePath("Content/Atlas/gamemode.png"));

      Entry = registry.GameModes.RegisterVersusGameMode(new JuggernautMode());
    }

    public void OnStartGame(Session session)
    {
    }

    public RoundLogic OnCreateRoundLogic(Session session)
    {
      return new JuggernautRoundLogic(session);
    }
  }
}
