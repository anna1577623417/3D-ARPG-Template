using UnityEngine;

namespace Arpg.Sandbox
{
    public sealed class HealthExperiment : MonoBehaviour
    {
        private readonly Health health = new Health(100);

        public int Current => health.Current;

        public void ApplyDamage() => health.Damage(25);

        public void ApplyHealing() => health.Heal(25);

        private void OnGUI()
        {
            GUILayout.BeginArea(new Rect(16, 16, 260, 150), GUI.skin.box);
            GUILayout.Label($"Health: {Current} / {health.Maximum}");
            if (GUILayout.Button("Damage 25", GUILayout.Height(40)))
                ApplyDamage();
            if (GUILayout.Button("Heal 25", GUILayout.Height(40)))
                ApplyHealing();
            GUILayout.EndArea();
        }
    }
}
