using UnityEngine;

namespace DarkCity.Abilities
{
    public enum AbilityTree { Martial, Hacker, Infiltrator, Support }
    public enum AbilityEffect { Dash, Shockwave, Heal, Cloak, Overclock, Disrupt, SuperJump }

    /// <summary>"Code" ability loaded into an operative's limited loadout at a hardline.</summary>
    [CreateAssetMenu(menuName = "Dark City/Ability")]
    public class AbilityDefinition : ScriptableObject
    {
        public string abilityId;
        public string displayName;
        [TextArea] public string description;
        public AbilityTree tree;
        public AbilityEffect effect;
        public int levelRequired = 1;
        public int loadoutCost = 1;
        public float cooldown = 8f;
        public float power = 10f;
        public float duration = 3f;
        public float radius = 5f;
        public GameObject vfx;
    }
}
