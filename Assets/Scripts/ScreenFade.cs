using System.Collections;
using UnityEngine;

namespace EldritchShop
{
    /// <summary>Darkens the whole screen between two places.</summary>
    public sealed class ScreenFade : MonoBehaviour
    {
        [SerializeField] private LookAndSoundData look;

        private float darkness;

        private void Awake() => useGUILayout = false;

        /// <param name="target">0 shows everything, 1 is black.</param>
        public IEnumerator FadeTo(float target)
        {
            while (!Mathf.Approximately(darkness, target))
            {
                darkness = Mathf.MoveTowards(darkness, target, Time.deltaTime / look.ScreenFadeSeconds);
                yield return null;
            }
        }

        private void OnGUI()
        {
            if (darkness <= 0f)
                return;

            // In front of every other placeholder.
            GUI.depth = -1;
            GUI.color = new Color(0f, 0f, 0f, darkness);
            GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), Texture2D.whiteTexture);
            GUI.color = Color.white;
        }
    }
}
