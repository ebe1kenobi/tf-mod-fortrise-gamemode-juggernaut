using System;
using FortRise;
using Microsoft.Extensions.Logging;

namespace TFModFortRiseJuggernaut
{
  /// <summary>
  /// Juggernaut : le premier kill couronne un archer surpuissant, et qui le tue prend
  /// sa place. Seuls les kills faits en Juggernaut comptent. Voir
  /// <see cref="JuggernautRoundLogic"/>.
  /// </summary>
  public class TFModFortRiseJuggernautModule : Mod
  {
    public static TFModFortRiseJuggernautModule? Instance;

    private static readonly Type[] Registerables = [
        typeof(JuggernautMode),
    ];

    private static readonly Type[] Hookables = [
        typeof(MyVersusModeButton),
    ];

    public static TFModFortRiseJuggernautSettings Settings =>
        Instance != null
            ? Instance.GetSettings<TFModFortRiseJuggernautSettings>()!
            : new TFModFortRiseJuggernautSettings();

    public TFModFortRiseJuggernautModule(IModContent content, IModuleContext context, ILogger logger)
        : base(content, context, logger)
    {
      Instance = this;
      TFModFortRiseJuggernaut.Logger.Init(logger);

      // Une inscription ou un accrochage qui echoue ne doit pas empecher le JEU de
      // demarrer : le prix d'un mode absent est une ligne de journal.
      foreach (var registerable in Registerables)
      {
        try
        {
          registerable.GetMethod(nameof(IRegisterable.Register))!
              .Invoke(null, [content, context.Registry]);
        }
        catch (Exception e)
        {
          TFModFortRiseJuggernaut.Logger.Error(
              $"{registerable.Name} non inscrit : {e.InnerException?.Message ?? e.Message}");
        }
      }

      foreach (var hookable in Hookables)
      {
        try
        {
          hookable.GetMethod(nameof(IHookable.Load))!.Invoke(null, [context.Harmony]);
        }
        catch (Exception e)
        {
          TFModFortRiseJuggernaut.Logger.Error(
              $"{hookable.Name} non accroche : {e.InnerException?.Message ?? e.Message}");
        }
      }
    }

    public override ModuleSettings CreateSettings()
    {
      return new TFModFortRiseJuggernautSettings();
    }

    /// <summary>
    /// Ecrit les reglages sur disque tout de suite : FortRise ne les enregistre qu'en
    /// sortant de SON menu d'options. SaveSettings est interne, d'ou la reflexion.
    /// </summary>
    public static void SaveSettingsNow()
    {
      if (Instance == null)
      {
        return;
      }

      try
      {
        var method = typeof(Mod).GetMethod("SaveSettings",
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
        method?.Invoke(Instance, null);
      }
      catch (Exception e)
      {
        TFModFortRiseJuggernaut.Logger.Info("[Juggernaut] reglages non enregistres : " + e.Message);
      }
    }
  }
}
