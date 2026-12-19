using Arcade.Core;
using UnityEngine;

namespace Arcade.SausageSlide
{
    public sealed partial class SnowWorld
    {
        public Mesh branch, canopy, rim, ropes, tower, chair, sash, clasp, turbo, twice;
        public Mesh snowball, wake, sight, passage, caution, dizzy;
        Transform tether, knot, stars;

        public void ShowStars(Vector3 point, float amount, float time)
        {
            stars.gameObject.SetActive(amount > .001f);
            if (amount <= .001f) return;
            stars.position = point + Vector3.up * 1.98f;
            stars.rotation = Quaternion.Euler(0,time*258,12);
            stars.localScale = Vector3.one * amount;
        }

        void BuildCrossings()
        {
            foreach (var c in pool)
            {
                c.ball = Piece("Snowball",c.root,snowball).transform;
                c.aim = Piece("Target",c.root,sight).transform;
                c.streak = Piece("Streak",c.root,wake).transform;
                c.lane = Piece("Safe passage",c.root,passage).transform;
                c.sign = Piece("Danger",c.root,caution).transform;
                for (int i = 0; i < 3; i++)
                    c.firs[i] = Piece("Treetop",c.root,canopy).transform;
                c.obstacle = Piece("Crossing",c.root,null);
                c.cables = Piece("Ropes",c.root,ropes).transform;
                c.mast = Piece("Mast",c.root,tower).transform;
                c.chair = Piece("Chair",c.root,chair).transform;
            }
            stars = Piece("Stars",transform,dizzy).transform;
            stars.gameObject.SetActive(false);
            tether = Piece("Scarf",transform,sash).transform;
            knot = Piece("Loop",transform,clasp).transform;
        }

        static void Stretch(Transform piece, Vector3 start, Vector3 end)
        {
            var vector = end - start;
            piece.SetPositionAndRotation(start, Quaternion.LookRotation(vector,Vector3.up));
            piece.localScale = new Vector3(1,1,vector.magnitude);
        }

        Vector3 CablePoint(SnowSection s, float d)
            => Position(s.Sample(d),d,0) + Vector3.up * SlideCourse.CableHeight;

        public void Scarf(SlideRun run, Transform collar)
        {
            bool hooked = run.Suspended && !run.Finished;
            tether.gameObject.SetActive(hooked);
            knot.gameObject.SetActive(hooked);
            if (!hooked) return;
            Vector3 p = CablePoint(run.Trail.At(run.Distance),run.Distance);
            knot.position = p;
            Stretch(tether,collar.position,p);
        }

        void PlaceCrossing(SnowSection s, Chunk c)
        {
            c.obstacle.sharedMesh = s.Style switch
            {
                Feature.Branch => branch, Feature.Ramp => rim, _ => null
            };
            c.obstacle.gameObject.SetActive(c.obstacle.sharedMesh != null);
            var view = c.obstacle.transform;
            view.position = Position(s.Sample(s.Mark),s.Mark,0);
            c.lane.gameObject.SetActive(s.Style == Feature.Lift);
            c.lane.position = view.position + new Vector3(s.Gate,5.81f,0);
            for (int lane = -1; lane <= 1; lane++)
            {
                var fir = c.firs[lane + 1];
                fir.gameObject.SetActive(s.HasTree(lane));
                fir.position = view.position + Vector3.right * (lane * SnowSection.LaneWidth);
            }
            c.sign.gameObject.SetActive(s.CliffSide != 0);
            if (s.CliffSide != 0)
            {
                float d = s.Start + s.Length * .15625f;
                var slope = s.Sample(d);
                c.sign.position = Position(slope,d,s.CliffSide * (slope.Width-.2f));
            }
            c.aim.gameObject.SetActive(false);
            c.ball.gameObject.SetActive(false);
            c.streak.gameObject.SetActive(false);
            c.cables.gameObject.SetActive(s.Cable);
            c.mast.gameObject.SetActive(s.Cable);
            c.chair.gameObject.SetActive(s.Cable && s.Style != Feature.Ramp);
            if (!s.Cable) return;
            float start = s.Style == Feature.Ramp ? s.Mark : s.Start;
            var a = CablePoint(s,start);
            var b = CablePoint(s,s.End);
            Stretch(c.cables,a,b);
            c.mast.position = a;
        }

        void DrawShot(SlideRun run, SnowSection s, Chunk c)
        {
            float t = run.ShotProgress(s);
            bool show = t >= 0 && t < 1 && !run.Finished;
            c.ball.gameObject.SetActive(show);
            c.aim.gameObject.SetActive(show);
            c.streak.gameObject.SetActive(show);
            if (!show) return;

            // Approach from above the piste. Align exactly with the hit plane at t = 1.
            var target = Position(s.Sample(s.Mark),s.Mark,0) + Vector3.up * (s.Cable ? 5.42f : 1.58f);
            float left = 1 - t;
            c.aim.position = target;
            c.aim.rotation = Quaternion.Euler(0,0,t*132);
            c.aim.localScale = Vector3.one * (.92f + .27f*left);
            c.ball.position = target + new Vector3(0,5.6f*t*left-1.11f*left,10.5f*left);
            c.ball.rotation = Quaternion.Euler(t*540,t*76,0);
            c.streak.position = c.ball.position;
            c.streak.rotation = Quaternion.Euler(0,0,85*t);
        }

        void DrawCrossing(SlideRun run, SnowSection s, Chunk c, bool replayLoss)
        {
            if (s.Shot) DrawShot(run,s,c);
            if (s.Style == Feature.Lift && (run.Distance > s.Mark + .9f || run.Finished && !replayLoss))
            {
                c.lane.gameObject.SetActive(false);
                foreach (var fir in c.firs) fir.gameObject.SetActive(false);
            }
            if (s.Cable)
            {
                // Cut off the part of the overhead line between the rider and the lens.
                float start = Mathf.Max(s.Style == Feature.Ramp ? s.Mark : s.Start,run.Distance-1.6f);
                bool visible = !run.Finished && start < s.End-.01f;
                c.cables.gameObject.SetActive(visible);
                if (visible) Stretch(c.cables,CablePoint(s,start),CablePoint(s,s.End));
                c.mast.gameObject.SetActive(!run.Finished && c.mast.position.z > run.Distance - Origin + 1);
            }
            if (s.Cable && s.Style != Feature.Ramp)
            {
                float d = s.Mark + Mathf.Sin(run.Seconds*.6f+s.Id)*4;
                c.chair.position = CablePoint(s,d) + Vector3.right*4.65f;
                c.chair.rotation = Quaternion.Euler(0,0,4*Mathf.Sin(run.Seconds*1.6f+s.Id));
            }
            if (s.Style == Feature.Ramp)
            {
                if (run.Finished && !replayLoss) c.obstacle.gameObject.SetActive(false);
                return;
            }
            if (run.Distance > s.Mark + .85f || run.Finished && !replayLoss && Mathf.Abs(s.Mark-run.Distance) < 11)
                c.obstacle.gameObject.SetActive(false);
        }
    }
}
