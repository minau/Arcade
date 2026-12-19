using Arcade.Core;
using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;

namespace Arcade.SausageSlide
{
    // One dynamic mesh for the two runner grooves, powder spray, flakes and bursts.
    public sealed class SnowSpray
    {
        const int Capacity = 128, Tracks = 54, Quads = Capacity + Tracks * 2;
        struct Flake { public Vector3 p, velocity; public float age, size; public Color32 tint; }
        readonly Flake[] flakes = new Flake[Capacity];
        readonly Vector3[] trail = new Vector3[Tracks];
        readonly Vector3[] points = new Vector3[Quads * 4], normals = new Vector3[Quads * 4];
        readonly Color32[] colors = new Color32[Quads * 4];
        readonly Mesh mesh;
        readonly SlideCamera camera;
        int cursor, trailIndex, trailSize;
        float rate, snow, oldOrigin;
        uint state = 375;
        static readonly Color32 White = new(255,255,255,255), Track = new(164,197,231,255);

        public SnowSpray(SlideCamera rig)
        {
            camera = rig;
            var obj = new GameObject("Powder",typeof(MeshFilter),typeof(MeshRenderer));
            obj.transform.SetParent(rig.transform,false);
            var view = obj.GetComponent<MeshRenderer>();
            view.sharedMaterial = rig.world.finish;
            view.shadowCastingMode = ShadowCastingMode.Off;
            mesh = new Mesh { name = "Flurries" };
            mesh.MarkDynamic();
            var indices = new int[Quads * 6];
            for (int i = 0; i < Quads; i++)
            {
                int k = i * 6, v = i * 4;
                indices[k] = v; indices[k+1] = v+1; indices[k+2] = v+2;
                indices[k+3] = v; indices[k+4] = v+2; indices[k+5] = v+3;
            }
            for (int i = 0; i < normals.Length; i++) normals[i] = Vector3.up;
            mesh.vertices = points;
            mesh.triangles = indices;
            mesh.normals = normals;
            obj.GetComponent<MeshFilter>().sharedMesh = mesh;
        }

        public void Dispose() => Object.Destroy(mesh);
        public void Reset()
        {
            trailSize = trailIndex = 0;
            System.Array.Clear(flakes,0,Capacity);
        }

        float Rnd()
        {
            state = unchecked(state * 1664525u + 1013904223u);
            return (state >> 8) * (1f / 16777216);
        }

        void Emit(Vector3 p, Vector3 velocity, float age, float size, Color32 tint) =>
            flakes[cursor++ % Capacity] = new Flake { p = p, velocity = velocity, age = age, size = size, tint = tint };

        public void Burst(bool confetti, bool crash)
        {
            for (int i = 0; i < (crash ? 72 : 26); i++)
            {
                var v = new Vector3(6*Rnd()-3, Rnd()*(crash ? 9 : 6), 5*Rnd()-2.5f);
                var color = !confetti ? White : i % 2 == 0 ? new Color32(255,186,35,255) : new Color32(251,68,64,255);
                Emit(camera.sled.position + Vector3.up*.39f,v,.46f+Rnd()*.49f,(confetti ? .079f : crash ? .29f : .087f) * Rnd(),color);
            }
        }

        void Quad(int k, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Color32 color)
        {
            int v = k * 4;
            points[v] = a; points[v+1] = b; points[v+2] = c; points[v+3] = d;
            colors[v] = colors[v+1] = colors[v+2] = colors[v+3] = color;
        }

        public void Draw(SlideRun run, float dt, bool active)
        {
            if (oldOrigin != camera.world.Origin) { Reset(); oldOrigin = camera.world.Origin; }
            var eye = camera.lens.transform;
            var x = eye.right; var y = eye.up;
            var sled = camera.sled;
            if (active && run.Height < .09f)
            {
                Vector3 p = sled.position + Vector3.up * .016f;
                if (trailSize == 0 || (trail[(trailIndex+Tracks-1)%Tracks] - p).sqrMagnitude > .066f)
                {
                    trail[trailIndex] = p;
                    trailIndex = (trailIndex + 1) % Tracks;
                    trailSize = Min(Tracks,trailSize+1);
                }
                rate += (14 + run.Slip * 122) * dt;
                while (rate >= 1)
                {
                    rate--;
                    float side = Rnd() < .5f ? -1 : 1;
                    Emit(p - sled.forward * .79f + sled.right * (.43f * side),
                        new Vector3(side * (1+3*Rnd()),.74f+4*Rnd(), -2*Rnd()),.15f+.31f*Rnd(),.035f+.076f*Rnd(),White);
                }
            }
            else trailSize = 0;
            snow += dt * 48;
            while (snow >= 1)
            {
                snow--;
                Emit(eye.position + eye.forward*(6+18*Rnd()) + x*(16*Rnd()-8) + y*(12*Rnd()-4),
                    Vector3.down,1,.014f+.024f*Rnd(),White);
            }
            for (int i = 0; i < Capacity; i++)
            {
                ref var f = ref flakes[i];
                float r = f.size * Clamp01((f.age -= dt)*5);
                if (r <= 0) { Quad(i,Vector3.zero,Vector3.zero,Vector3.zero,Vector3.zero,White); continue; }
                f.p += f.velocity * dt;
                f.velocity.y -= dt * (f.size > .037f ? 14 : 1.4f);
                Quad(i,f.p+x*r,f.p-y*r,f.p-x*r,f.p+y*r,f.tint);
            }
            for (int j = 0; j < Tracks; j++)
            for (int i = 0; i < 2; i++)
            {
                int n = (trailIndex - j - 1 + Tracks) % Tracks;
                Vector3 offset = Vector3.right * (i == 0 ? -.4f : .4f);
                Vector3 a = trail[n]+offset, b = trail[(n+Tracks-1)%Tracks]+offset;
                var w = Vector3.right * (j+1 < trailSize ? .038f : 0);
                Quad(Capacity+2*j+i,a-w,a+w,b+w,b-w,Track);
            }
            mesh.vertices = points;
            mesh.colors32 = colors;
            mesh.bounds = new Bounds(sled.position, Vector3.one * 85);
        }
    }
}
