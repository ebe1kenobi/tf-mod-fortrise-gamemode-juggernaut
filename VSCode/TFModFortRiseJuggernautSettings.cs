using FortRise;

namespace TFModFortRiseJuggernaut
{
  /// <summary>
  /// Les trois nombres qui font le rythme d'une manche. Reglables aussi par Y: RULES
  /// sur le bouton de mode (voir UIVersusJuggernautPopup).
  ///
  /// Le delai de retour est en DIXIEMES de seconde, comme dans CTF : l'API des reglages
  /// ne pose que des entiers.
  /// </summary>
  public class TFModFortRiseJuggernautSettings : ModuleSettings
  {
    /// <summary>Kills a faire EN TANT QUE Juggernaut pour prendre la manche.</summary>
    public int killsToWin { get; set; } = 5;

    /// <summary>Dixiemes de seconde avant qu'un archer tombe ne revienne.</summary>
    public int respawnTenths { get; set; } = 20;

    /// <summary>Secondes sans bouclier avant qu'il revienne au Juggernaut.</summary>
    public int shieldSeconds { get; set; } = 5;

    public override void Create(ISettingsCreate settings)
    {
      settings.CreateNumber("kills to win (as Juggernaut)", killsToWin,
          (x) => { killsToWin = x; TFModFortRiseJuggernautModule.SaveSettingsNow(); }, 1, 15);

      settings.CreateNumber("respawn delay (tenths of a second)", respawnTenths,
          (x) => { respawnTenths = x; TFModFortRiseJuggernautModule.SaveSettingsNow(); }, 0, 100);

      settings.CreateNumber("shield recharge (seconds)", shieldSeconds,
          (x) => { shieldSeconds = x; TFModFortRiseJuggernautModule.SaveSettingsNow(); }, 1, 15);
    }
  }
}
