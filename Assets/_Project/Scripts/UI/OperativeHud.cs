using DarkCity.Combat;
using DarkCity.Progression;
using UnityEngine;

namespace DarkCity.UI
{
    /// <summary>Temporary prototype HUD: health, focus, level/XP, money, ammo, system alert.</summary>
    public class OperativeHud : MonoBehaviour
    {
        public Health health;
        public FocusMeter focus;
        public Gunplay guns;

        GUIStyle _s, _big;
        static readonly string[] AlertNames = { "CALM", "WATCHED", "HUNTED", "LOCKDOWN" };

        void OnGUI()
        {
            if (_s == null)
            {
                _s = new GUIStyle(GUI.skin.label) { fontSize = 18 };
                _s.normal.textColor = new Color(0.6f, 1f, 0.7f);
                _big = new GUIStyle(_s) { fontSize = 26, fontStyle = FontStyle.Bold };
            }
            var d = OperativeProgress.Data;
            GUI.Label(new Rect(20, 20, 600, 30), $"LV {d.level}   XP {d.xp}/{OperativeProgress.XpToNext}   $ {d.money}", _s);
            if (health) GUI.Label(new Rect(20, 45, 400, 30), $"HEALTH {Mathf.CeilToInt(health.Current)}/{health.maxHealth:0}", _s);
            if (focus) GUI.Label(new Rect(20, 70, 400, 30), $"FOCUS {focus.Value01 * 100f:0}%{(focus.Active ? "  ACTIVE" : "")}", _s);
            if (guns && guns.Drawn) GUI.Label(new Rect(Screen.width - 220, Screen.height - 60, 200, 30), $"{guns.guns[guns.current].id.ToUpper()}  {guns.Ammo}", _s);
            var alert = SystemAlert.Instance;
            if (alert && alert.Level > 0)
                GUI.Label(new Rect(Screen.width / 2f - 150, 20, 300, 40), $"SYSTEM {AlertNames[Mathf.Min(alert.Level, 3)]}", _big);
        }
    }
}
