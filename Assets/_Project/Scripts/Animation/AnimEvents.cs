using System;
using UnityEngine;

namespace DarkCity.Animation
{
    /// <summary>Gameplay scripts announce actions here ("Light1", "Heavy2", "Dodge", "Fire"...); animators listen.</summary>
    public static class AnimEvents
    {
        public static event Action<GameObject, string> Fired;
        public static void Fire(GameObject who, string action) => Fired?.Invoke(who, action);
    }
}
