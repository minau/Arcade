using Arcade.Core;
using UnityEngine;

namespace Arcade.NeonReflex
{
    public sealed class ReflexView : MonoBehaviour
    {
        public Camera lens;
        public MeshFilter[] buttons;
        public Mesh[] caps, sparks;
        public MeshFilter[] bursts;
        public Transform[] pulses;
        readonly float[] press = new float[ReflexRules.Count];
        readonly float[] burst = new float[ReflexRules.Count];
        readonly LightKind[] shown = new LightKind[ReflexRules.Count];
        const float Height = .35f;
        static readonly LightKind[] Demo = { LightKind.Cyan, LightKind.Off, LightKind.Trap,
            LightKind.Off, LightKind.Gold, LightKind.Off, LightKind.Off, LightKind.Cyan, LightKind.Off };

        public static Vector3 Position(int i) => new((i % 3 - 1) * 2.08f, 0, (1 - i / 3) * 2.08f - .43f);
        public Vector3 Center(int i) => lens.WorldToScreenPoint(Position(i) + Vector3.up * Height);

        public void Frame(int width, int height, Rect bounds, float scale, bool menu)
        {
            float top = menu ? 105 : 124;
            float bottom = menu ? 209 : 87;
            float available = bounds.height - (top + bottom) * scale;
            float unit = Mathf.Min(bounds.width / 7.72f, available / 8.82f);
            lens.orthographic = true;
            lens.orthographicSize = height * .5f / unit;
            var t = lens.transform;
            t.rotation = Quaternion.Euler(72, 0, 0);
            float offset = (bounds.center.y - height * .5f + (bottom - top) * scale * .5f) / unit;
            t.position = -t.forward * 14 - t.up * offset + t.right * ((width * .5f - bounds.center.x) / unit);
            t.GetChild(0).localScale = new Vector3(width, height, 1) / (2 * unit) * 1.03f;
        }

        public int Pick(Vector2 screen, float radius)
        {
            var ray = lens.ScreenPointToRay(screen);
            var p = ray.origin + ray.direction * ((Height - ray.origin.y) / ray.direction.y);
            p.y = 0;
            for (int i = 0; i < buttons.Length; i++)
                if ((p - Position(i)).sqrMagnitude <= radius * radius) return i;
            return -1;
        }

        public void ResetBoard(bool demo)
        {
            for (int i = 0; i < buttons.Length; i++)
            {
                press[i] = burst[i] = 1;
                pulses[i].gameObject.SetActive(false);
                bursts[i].gameObject.SetActive(false);
                buttons[i].transform.localPosition = Position(i);
                shown[i] = demo ? Demo[i] : LightKind.Off;
                buttons[i].sharedMesh = caps[(int)shown[i]];
            }
        }

        public void Feedback(int i, LightKind kind, bool missed)
        {
            if (!missed) press[i] = 0;
            burst[i] = 0;
            bursts[i].sharedMesh = sparks[missed || kind == LightKind.Off ? (int)LightKind.Trap : (int)kind];
            bursts[i].gameObject.SetActive(true);
        }

        public void Draw(ReflexRules game, float dt, float travel)
        {
            for (int i = 0; i < buttons.Length; i++)
            {
                var light = game[i];
                if (shown[i] != light.kind)
                {
                    shown[i] = light.kind;
                    buttons[i].sharedMesh = caps[(int)light.kind];
                    pulses[i].gameObject.SetActive(light.kind != LightKind.Off);
                }
                if (light.kind != LightKind.Off)
                {
                    float remaining = (light.end - game.Ticks) / (float)(light.end - light.start);
                    pulses[i].localScale = Vector3.one * Mathf.Lerp(.73f, 1.02f, remaining);
                }
                if (press[i] < .25f)
                {
                    float t = Mathf.Min(1, press[i] / .20f);
                    float depth = t < .17f ? .67f + t * 1.94f :
                        Mathf.Cos((t - .17f) * 6.7f) * Mathf.Pow((1 - t) / .83f, 2);
                    buttons[i].transform.localPosition = Position(i) - Vector3.up * (depth * travel);
                    press[i] += dt;
                    if (press[i] >= .25f) buttons[i].transform.localPosition = Position(i);
                }
                if (burst[i] < .34f)
                {
                    float t = Mathf.Min(1, (burst[i] += dt) / .34f);
                    var fx = bursts[i].transform;
                    fx.localPosition = Position(i) + Vector3.up * (.45f + 1.45f * t - 1.13f * t * t);
                    fx.localRotation = Quaternion.Euler(0, 28 * t, 0);
                    fx.localScale = new Vector3(.56f + .72f * t, 1 - t, .56f + .72f * t);
                    if (t >= 1) fx.gameObject.SetActive(false);
                }
            }
        }
    }
}
