using System.Linq;
using DarkCity.Data;
using DarkCity.Net;
using DarkCity.Progression;
using UnityEngine;

namespace DarkCity.UI
{
    /// <summary>Dojo master / code trainer: learn abilities by level, prerequisite and price.</summary>
    public class AbilityTrainer : ProximityMenu
    {
        public string tree;   // empty = all trees

        protected override void DrawBody()
        {
            var d = OperativeProgress.Data;
            var net = NetClient.Instance;
            bool online = net && net.Connected;
            GUILayout.Label($"Level {d.level}   ${d.money}", UiState.Text);
            foreach (var a in GameData.Abilities.Values.Where(a => string.IsNullOrEmpty(tree) || a.tree == tree).OrderBy(a => a.levelRequired))
            {
                bool known = d.unlockedAbilities.Contains(a.abilityId);
                bool prereq = string.IsNullOrEmpty(a.requires) || d.unlockedAbilities.Contains(a.requires);
                GUILayout.BeginHorizontal();
                GUILayout.Label($"{a.tree}: {a.abilityId.Replace('_', ' ')}  lv {a.levelRequired}  ${a.cost}{(known ? "  [known]" : !prereq ? $"  (needs {a.requires})" : "")}", UiState.Text, GUILayout.Width(400));
                GUI.enabled = !known && prereq && d.level >= a.levelRequired && d.money >= a.cost;
                if (GUILayout.Button("Learn", UiState.Button, GUILayout.Width(80)))
                {
                    if (online) net.LearnAbility(a.abilityId);
                    else if (OperativeProgress.TrySpend(a.cost)) { d.unlockedAbilities.Add(a.abilityId); OperativeProgress.Save(); }
                }
                GUI.enabled = true;
                GUILayout.EndHorizontal();
            }
        }
    }
}
