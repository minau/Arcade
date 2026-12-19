using Arcade.Core;
using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;

namespace Arcade.SausageSlide
{
    // Geometry is rewritten only when a span passes behind the follow camera.
    // The snow, shoulders and ice share vertices at every cross section.
    public sealed partial class SnowWorld : MonoBehaviour
    {
        public Mesh[] models;
        public Mesh biscuit;
        public Material finish, powder;
        const int Rows = 33, Columns = 19, Patch = 13;
        const int StripeStart = Rows * Columns + Patch * SnowSection.Capacity;
        const int StripeCount = 20, Size = StripeStart + StripeCount * 4;
        readonly Vector3[] vertices = new Vector3[Size];
        readonly Color32[] colors = new Color32[Size];
        readonly int[] indices = new int[(Rows - 1) * (Columns - 1) * 6 + SnowSection.Capacity * 36 + StripeCount * 6];
        readonly Chunk[] pool = new Chunk[SlideCourse.Pool];
        Transform mountains, balloon;
        public Transform Shadow { get; private set; }
        public float Origin { get; private set; }

        sealed class Chunk
        {
            public int id;
            public Transform root;
            public MeshFilter obstacle;
            public Transform cables, mast, chair, aim, ball, streak, lane, sign;
            public readonly Transform[] firs = new Transform[3];
            public readonly Transform[] treats = new Transform[SnowSection.Capacity];
            public Mesh snow;
            public readonly MeshFilter[] obstacles = new MeshFilter[SnowSection.Capacity];
            public readonly Transform[] posts = new Transform[10], trees = new Transform[8];
        }

        MeshFilter Piece(string label, Transform parent, Mesh mesh)
        {
            var obj = new GameObject(label, typeof(MeshFilter), typeof(MeshRenderer));
            obj.transform.SetParent(parent,false);
            var view = obj.GetComponent<MeshRenderer>();
            view.sharedMaterial = finish;
            view.shadowCastingMode = ShadowCastingMode.Off;
            view.lightProbeUsage = LightProbeUsage.Off;
            view.reflectionProbeUsage = ReflectionProbeUsage.Off;
            var filter = obj.GetComponent<MeshFilter>();
            filter.sharedMesh = mesh;
            return filter;
        }

        public void Build()
        {
            int k = 0;
            for (int j = 0; j < Rows - 1; j++)
            for (int i = 0; i < Columns - 1; i++)
            {
                int a = j * Columns + i;
                indices[k++] = a; indices[k++] = a + Columns; indices[k++] = a + 1;
                indices[k++] = a + Columns; indices[k++] = a + Columns + 1; indices[k++] = a + 1;
            }
            for (int j = 0; j < SnowSection.Capacity; j++)
            {
                int root = Rows * Columns + Patch * j;
                for (int i = 0; i < 12; i++)
                {
                    indices[k++] = root;
                    indices[k++] = root + 1 + (i+1)%12;
                    indices[k++] = root + 1 + i;
                }
            }
            for (int i = 0; i < StripeCount; i++)
            {
                int a = StripeStart + i*4;
                indices[k++] = a; indices[k++] = a+1; indices[k++] = a+2;
                indices[k++] = a; indices[k++] = a+2; indices[k++] = a+3;
            }
            for (int i = 0; i < pool.Length; i++)
            {
                var chunk = pool[i] = new Chunk();
                chunk.snow = new Mesh { name = "Piste" };
                chunk.snow.MarkDynamic();
                chunk.root = Piece("Section",transform,chunk.snow).transform;
                chunk.root.GetComponent<MeshRenderer>().sharedMaterial = powder;
                for (int a = 0; a < chunk.obstacles.Length; a++) chunk.obstacles[a] = Piece("Obstacle",chunk.root,null);
                for (int a = 0; a < chunk.treats.Length; a++) chunk.treats[a] = Piece("Biscuit",chunk.root,biscuit).transform;
                for (int a = 0; a < chunk.posts.Length; a++) chunk.posts[a] = Piece("Marker",chunk.root,models[6]).transform;
                for (int a = 0; a < chunk.trees.Length; a++) chunk.trees[a] = Piece("Pines",chunk.root,models[7]).transform;
            }
            BuildCrossings();
            mountains = Piece("Alps",transform,models[8]).transform;
            balloon = Piece("Balloon",transform,models[9]).transform;
            balloon.localRotation = Quaternion.Euler(-90,0,0);
            Shadow = Piece("Shadow",transform,models[10]).transform;
        }

        public void Refresh(SlideRun run, bool reset = false, bool replayLoss = false)
        {
            float origin = Floor(run.Distance / 256) * 256;
            bool rebuild = reset || Origin != origin;
            Origin = origin;
            for (int i = 0; i < pool.Length; i++)
            {
                var section = run.Trail[i];
                var chunk = pool[section.Id % pool.Length];
                if (rebuild || section.Id != chunk.id) Populate(chunk, section);
                bool visible = section.Start < run.Distance + 136 && section.End > run.Distance - 17;
                if (chunk.root.gameObject.activeSelf != visible) chunk.root.gameObject.SetActive(visible);
                if (visible)
                {
                    DrawBiscuits(run, section, chunk);
                    DrawCrossing(run, section, chunk, replayLoss);
                }
                if (visible && (run.Distance > section.Mark + 1.8f || run.Finished && !replayLoss && Mathf.Abs(section.Mark - run.Distance) < 10))
                    foreach (var piece in chunk.obstacles) piece.gameObject.SetActive(false);
                if (run.Finished && !replayLoss && visible)
                {
                    foreach (var post in chunk.posts)
                        if (Mathf.Abs(post.position.z - (run.Distance - Origin)) < 10) post.gameObject.SetActive(false);
                    foreach (var tree in chunk.trees)
                        if (Mathf.Abs(tree.position.z - (run.Distance - Origin)) < 12) tree.gameObject.SetActive(false);
                }
            }
            var p = Position(run.Ground, run.Distance, 0);
            mountains.position = p - Vector3.up * 41;
            balloon.position = p + new Vector3(12 * Sin(run.Distance * .009f + .8f), 3 + 2 * Sin(run.Seconds), 53);
            Shadow.position = p + new Vector3(run.X,.046f,0);
            Shadow.rotation = Quaternion.Euler(-Atan(run.Ground.Grade) * Rad2Deg,0,0);
            Shadow.localScale = Vector3.one * Max(.21f,1 - .16f * run.Height);
            Shadow.gameObject.SetActive(!run.Trail.At(run.Distance).IsGap(run.Distance));
        }

        public Vector3 Position(Slope s, float d, float x) => new(s.X + x, s.Y + Origin * .235f, d - Origin);

        void DrawBiscuits(SlideRun run, SnowSection s, Chunk chunk)
        {
            for (int j = 0; j < s.BiscuitCount; j++)
            {
                var tr = chunk.treats[j];
                var b = s.Biscuits[j];
                float ahead = b.Distance - run.Distance;
                bool show = !run.Finished && j >= s.PassedBiscuits && ahead >= 0 && ahead <= 38;
                if (tr.gameObject.activeSelf != show) tr.gameObject.SetActive(show);
                if (!show) continue;
                float phase = run.Seconds * 4.2f - .32f * j;
                var point = s.Sample(b.Distance);
                tr.position = Position(point,b.Distance,b.Offset) + Vector3.up * (.73f + .062f * Sin(phase));
                tr.rotation = Quaternion.Euler(27,Atan(point.Turn)*Rad2Deg + 10*Sin(phase), 12 + 6*Cos(phase));
                tr.localScale = Vector3.one * Mathf.Clamp01((38 - ahead) * .2f);
            }
        }

        void Populate(Chunk chunk, SnowSection section)
        {
            chunk.id = section.Id;
            for (int i = 0; i < chunk.treats.Length; i++)
            {
                var tr = chunk.treats[i];
                tr.gameObject.SetActive(false);
                if (i < section.BiscuitCount)
                    tr.GetComponent<MeshFilter>().sharedMesh = section.Biscuits[i].Power switch
                    {
                        TreatPower.Turbo => turbo, TreatPower.Double => twice, _ => biscuit
                    };
            }
            var origin = Position(section.A, section.Start, 0);
            chunk.root.position = origin;
            float mid = section.Mark;
            var surface = section.Sample(mid);
            float pitch = -Atan(surface.Grade)*Rad2Deg;
            bool ramp = section.Style == Feature.Ramp;
            PlaceCrossing(section,chunk);
            for (int i = 0; i < chunk.obstacles.Length; i++)
            {
                var obj = chunk.obstacles[i];
                bool active = ramp ? i == 0 : i < section.Count;
                obj.gameObject.SetActive(active);
                if (!active) continue;
                var block = section.Blocks[i];
                obj.sharedMesh = models[ramp ? 5 : (int)block.Kind];
                obj.transform.position = Position(surface,mid,ramp ? section.Gate : block.Offset);
                obj.transform.rotation = Quaternion.Euler(ramp || block.Kind == Hazard.Log ? pitch : 0,0,0);
            }
            for (int i = 0; i < chunk.posts.Length; i++)
            {
                float d = section.Start + section.Length * ((i/2 + .31f) / 5);
                var s = section.Sample(d);
                if (section.IsGap(d) || section.IsCliff(d,i%2 == 0 ? 1 : -1)) { chunk.posts[i].gameObject.SetActive(false); continue; }
                chunk.posts[i].gameObject.SetActive(true);
                chunk.posts[i].position = Position(s,d,(i%2 == 0 ? 1 : -1) * (s.Width + .27f));
            }
            for (int i = 0; i < chunk.trees.Length; i++)
            {
                var t = chunk.trees[i];
                t.gameObject.SetActive(true);
                bool forest = section.Style == Feature.Woods;
                float d = section.Start + section.Length * ((i/2 + .37f) / 4);
                var s = section.Sample(d);
                if (section.IsGap(d) || section.CliffSide == (i%2 == 0 ? 1 : -1)) { t.gameObject.SetActive(false); continue; }
                float variation = Sin(section.Id * 13 + i * 31);
                float side = i%2 == 0 ? 1 : -1;
                float scale = (forest ? 1.18f : .91f) + .28f * variation;
                float edge = forest ? 3.6f : 5.2f + 1.72f * variation;
                t.position = Position(s,d,side * (s.Width + edge)) + Vector3.up * .32f;
                t.localRotation = Quaternion.Euler(0,side == 1 ? 0 : 180,0);
                t.localScale = Vector3.one * scale;
            }

            for (int j = 0; j < Rows; j++)
            {
                float d = section.Start + section.Length * j / (Rows-1);
                if (ramp && j > 16)
                {
                    // Duplicate the two rims at the top and the bottom of the rock faces.
                    if (j <= 25) d = mid + SlideCourse.Gap * Min(1,(j-17)/7f);
                    else d = mid + SlideCourse.Gap + (section.End-mid-SlideCourse.Gap)*(j-26)/6;
                }
                var s = section.Sample(d);
                for (int i = 0; i < Columns; i++)
                {
                    int n = i - Columns/2;
                    int side = n < 0 ? -1 : 1;
                    int a = Abs(n);
                    float x = side * (a switch
                    {
                        9 => s.Width + 40, 8 => s.Width + 17, 7 => s.Width + 6,
                        6 => s.Width + .99f, 5 => s.Width + .18f, 4 => s.Width, _ => s.Width * a / 4
                    });
                    float h = a switch
                    {
                        9 => 12 + 6*Sin(d*.057f+side), 8 => 5 + 2.4f*Cos(d*.085f+side),
                        7 => 1.05f+.61f*Sin(d*.21f+side), 6 => .24f, _ => 0
                    };
                    int k = j * Columns + i;
                    vertices[k] = Position(s,d,x) - origin + h * Vector3.up;
                    if (section.IsCliff(d,x))
                    {
                        if (a == 5)
                        {
                            colors[k] = (j/2)%2 == 0 ? new Color32(255,176,32,255) : new Color32(42,44,74,255);
                            vertices[k] = Position(s,d,side * (s.Width - .02f)) - origin;
                            continue;
                        }
                        if (a == 4)
                        {
                            vertices[k] -= Vector3.right * (side * .42f);
                            colors[k] = new Color32(239,246,255,255);
                            continue;
                        }
                        if (a > 5)
                        {
                            float depth = a == 6 ? .32f : a == 9 ? 4 : 15 + Sin(j*1.41f)*2;
                            float dx = side * (s.Width + (a == 6 ? .08f : a == 7 ? .18f : a == 8 ? 20 : 42));
                            vertices[k] = Position(s,d,dx) - origin - Vector3.up*depth;
                            colors[k] = a >= 8 ? new Color32(78,117,185,255) :
                                a == 6 ? new Color32(53,(byte)(77+17*(j%3)),154,255) : new Color32(32,54,112,255);
                            continue;
                        }
                    }
                    if (ramp && j >= 17 && j <= 25 && a < 8)
                    {
                        float depth = j == 25 ? .25f + .44f * Abs(Sin(x * 5)) : 13 + Cos(x*6 + j) * 2;
                        vertices[k] -= Vector3.up * depth;
                        colors[k] = j == 25 ? new Color32(47,(byte)(74 + (a%3)*16),158,255) :
                            new Color32((byte)(27 + a*3),38,84,255);
                        continue;
                    }
                    bool ice = section.OnIce(d,x);
                    colors[k] = ice ? new Color32(68,204,245,255) :
                        a == 5 ? new Color32(84,150,225,255) : a >= 7 ? new Color32(157,198,246,255) :
                        new Color32((byte)(214 + Sin(d*.39f+x)*7),235,255,255);
                }
            }
            // Ground contact patches follow the slope and share the snow draw call.
            for (int i = 0; i < SnowSection.Capacity; i++)
            {
                int start = Rows * Columns + i * Patch;
                for (int j = 0; j < Patch; j++)
                {
                    if (i >= section.Count) { vertices[start+j] = Vector3.zero; continue; }
                    var block = section.Blocks[i];
                    float angle = j * PI/6;
                    float radius = j == 0 ? 0 : 1;
                    float dx = block.Offset + .36f + Cos(angle) * radius * (block.Radius + .34f);
                    float dz = Sin(angle) * radius * .85f;
                    vertices[start+j] = Position(surface,mid,dx) + new Vector3(0,.044f+dz*surface.Grade,dz) - origin;
                    colors[start+j] = j == 0 ? new Color32(131,163,208,255) : new Color32(169,201,235,255);
                }
            }
            // Flat colour per stripe keeps the hazard pattern sharp across a bend.
            if (section.CliffSide == 0)
                System.Array.Clear(vertices,StripeStart,StripeCount*4);
            else
            {
                for (int i = 0; i < StripeCount; i++)
                {
                    int start = StripeStart + 4*i;
                    for (int corner = 0; corner < 4; corner++)
                    {
                        bool right = corner >= 2;
                        float t = (i + (corner == 1 || corner == 2 ? 1 : 0)) / (float)StripeCount;
                        float d = section.Start + section.Length * (.1875f + .625f*t);
                        var point = section.Sample(d);
                        float x = section.CliffSide * (point.Width-.38f) + (right ? .33f : -.33f);
                        vertices[start+corner] = Position(point,d,x)-origin + Vector3.up*.067f;
                        colors[start+corner] = i%2 == 0 ? new Color32(255,172,26,255) : new Color32(36,38,72,255);
                    }
                }
            }
            chunk.snow.vertices = vertices;
            chunk.snow.colors32 = colors;
            if (chunk.snow.subMeshCount == 0 || chunk.snow.GetIndexCount(0) == 0) chunk.snow.triangles = indices;
            chunk.snow.RecalculateNormals();
            chunk.snow.RecalculateBounds();
        }

        void OnDestroy()
        {
            if (!Application.isPlaying) return;
            foreach (var chunk in pool) if (chunk != null) Destroy(chunk.snow);
        }
    }
}
