using System;
using Arcade.Core;
using Arcade.Shared;
using Arcade.UI;
using UnityEngine;
using UnityEngine.UI;

namespace Arcade.SausageSlide
{
    public sealed class SlideHud : ArcadeHud
    {
        static readonly Color32 Lake = new(25,39,78,243), Peach = new(239,71,55,255), Sun = new(255,215,79,255);
        RectTransform safe, menu, play, pause, records, result, hint, bonus, badge;
        Text power, high, distance, points, chain, notice, award, title, reason, total, best, speed, terrain, biscuits, gain, collected;
        RectTransform pocket;
        float treatTime;
        readonly Text[] values = new Text[8];
        SlideController game;
        float age, clock;
        int previousDistance, previousScore, previousChain, previousSpeed;
        public Canvas Canvas { get; private set; }
        public bool AtHome => menu.gameObject.activeSelf;

        RectTransform Page(string name)
        {
            var obj = Rect(safe,name,Middle,0,0,0,0);
            Stretch(obj);
            return obj;
        }

        RectTransform Card(Transform parent, Vector2 anchor, float x, float y, float w, float h)
        {
            var r = Rect(parent,"Card",anchor,x,y,w,h);
            Art(r,Lake,22);
            return r;
        }

        void Action(Transform parent,string name,float x,float y,float width,Action callback,bool main = false)
        {
            var b = ButtonAt(parent,Middle,x,y,width,() => { game.Click(); callback(); },main);
            b.name = name;
            b.GetComponent<ArcadeGraphic>().color = main ? Sun : new Color32(137,185,232,255);
            b.GetComponent<Button>().targetGraphic.color = main ? Peach : Lake;
            Label(b,name,0,1,width-8,34,main?20:16,White);
        }

        public void Build(SlideController owner)
        {
            game = owner;
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var root = Rect(transform,"Slide HUD",Middle,0,0,0,0);
            Canvas = root.gameObject.AddComponent<Canvas>();
            Canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            Canvas.sortingOrder = 12;
            root.gameObject.AddComponent<GraphicRaycaster>();
            safe = Rect(root,"Safe Area",Middle,0,0,0,0);
            menu = Page("Menu");
            play = Page("Run");
            records = Page("Statistics");
            result = Page("Results");
            pause = Page("Pause");

            var marquee = Rect(menu,"Marquee",Top,0,-55,410,83);
            Art(marquee,White,0,ArcadeGraphic.Shape.Logo).logoText = Copy.SlideTitle;
            marquee.localScale = Vector3.one * .89f;
            high = Label(Card(menu,Top,0,-113,265,40),"",0,0,252,31,17,Sun);
            var actions = Rect(menu,"Play",Bottom,0,81,356,126);
            Action(actions,Copy.SlidePlay,0,35,346,game.Begin,true);
            Action(actions,Copy.Back,-89,-28,166,game.Leave);
            Action(actions,Copy.Stats,89,-28,166,Statistics);

            var hud = Card(play,Top,-28,-48,316,72);
            distance = Label(hud,"",-94,10,125,35,22,White);
            pocket = Rect(hud,"Biscuit",Middle,-9,0,52,61);
            var bone = Rect(pocket,"Bone",Middle,0,11,30,8);
            bone.localRotation = Quaternion.Euler(0,0,14);
            Art(bone,Sun,3);
            for (int x = -1; x <= 1; x+=2)
            for (int y = -1; y <= 1; y+=2)
                Art(Rect(bone,"Tip",Middle,x*12,y*3,11,11),Sun,5.5f);
            biscuits = Label(pocket,"",0,-14,62,26,16,White);
            gain = Label(play,"",0,0,214,44,21,Sun);
            gain.rectTransform.anchorMin = gain.rectTransform.anchorMax = Top;
            var outline = gain.gameObject.AddComponent<Outline>();
            outline.effectDistance = new Vector2(1.7f,-1.7f);
            outline.effectColor = Lake;
            points = Label(hud,"",84,10,137,35,21,Sun);
            speed = Label(hud,"",-94,-17,132,25,14,Dim);
            chain = Label(hud,"",84,-17,143,25,14,Cyan);
            var button = ButtonAt(play,Top,163,-48,53,game.TogglePause);
            button.name = Copy.Pause;
            button.GetComponent<Button>().targetGraphic.color = Lake;
            for (int i = -1; i <= 1; i+=2) Art(Rect(button,"Pause",Middle,i*5,0,5,19),White,2);
            hint = Card(play,Top,0,-156,360,61);
            notice = Label(hint,"",0,0,343,50,17,White);
            bonus = Card(play,Top,0,-139,292,43);
            award = Label(bonus,"",0,0,284,38,18,Sun);
            terrain = Label(Card(play,Bottom,0,31,124,39),Copy.SlideIce,0,0,108,33,17,Cyan);

            power = Label(Card(play,Bottom,0,84,252,38),"",0,0,238,32,17,Sun);
            var card = Card(pause,Middle,0,0,356,347);
            Label(card,Copy.Pause,0,128,312,43,29,Sun);
            Action(card,Copy.Resume,0,58,306,game.TogglePause,true);
            Action(card,Copy.Restart,0,-5,306,game.Begin);
            Action(card,Copy.SlideMenu,0,-68,306,game.Menu);
            Action(card,Copy.Leave,0,-131,306,game.Leave);
            var stats = Card(records,Middle,0,0,380,508);
            Label(stats,Copy.Stats,0,211,340,50,27,White);
            string[] lines = { Copy.SlideFar, Copy.SlideHigh, Copy.SlideChain, Copy.Games, Copy.SlideTotal, Copy.SlideJumps, Copy.SlideBiscuits, Copy.SlideRows };
            for (int i = 0; i < values.Length; i++)
            {
                float y = 154 - i * 43;
                Label(stats,lines[i],-58,y,209,36,16,White,false,TextAnchor.MiddleLeft);
                values[i] = Label(stats,"",97,y,128,37,17,Sun,true,TextAnchor.MiddleRight);
            }
            Action(stats,Copy.Back,0,-202,302,game.Menu,true);

            badge = Card(result,Top,0,-60,352,78);
            title = Label(badge,"",0,11,330,38,23,Sun);
            reason = Label(badge,"",0,-17,328,26,15,White);
            var sheet = Card(result,Bottom,0,144,377,262);
            total = Label(sheet,"",0,101,353,42,25,White);
            collected = Label(sheet,"",0,34,350,28,15,Cyan);
            best = Label(sheet,"",0,65,352,36,16,Sun);
            Action(sheet,Copy.SlideRetry,0,-21,335,game.Begin,true);
            Action(sheet,Copy.SlideMenu,-87,-86,163,game.Menu);
            Action(sheet,Copy.Leave,87,-86,163,game.Leave);
        }

        public void Layout(int w,int h,Rect area)
        {
            Canvas.scaleFactor = Mathf.Max(.08f,Mathf.Min(area.width/420,area.height/714));
            safe.anchorMin = new Vector2(area.xMin/w,area.yMin/h);
            safe.anchorMax = new Vector2(area.xMax/w,area.yMax/h);
            safe.offsetMin = safe.offsetMax = Vector2.zero;
        }

        void Show(RectTransform page)
        {
            menu.gameObject.SetActive(page == menu);
            play.gameObject.SetActive(page == play);
            records.gameObject.SetActive(page == records);
            result.gameObject.SetActive(page == result);
            pause.gameObject.SetActive(page == pause);
        }

        public void Home()
        {
            Show(menu);
            high.text = string.Format(Copy.SlideRecords,game.Stats.bestDistance,game.Stats.bestScore);
        }

        void Statistics()
        {
            Show(records);
            var s = game.Stats;
            values[0].text = string.Format(Copy.Meters,s.bestDistance);
            values[1].text = string.Format(Copy.SlidePoints,s.bestScore);
            values[2].text = s.bestChain.ToString("N0");
            values[3].text = s.games.ToString("N0");
            values[4].text = string.Format(Copy.Meters,s.totalDistance);
            values[5].text = s.jumps.ToString("N0");
            values[6].text = s.biscuits.ToString("N0");
            values[7].text = s.fullRows.ToString("N0");
        }

        public void StartRun()
        {
            Show(play);
            previousChain = previousDistance = previousScore = previousSpeed = -1;
            bonus.gameObject.SetActive(false);
            treatTime = 0;
            gain.gameObject.SetActive(false);
            pocket.localScale = Vector3.one;
            biscuits.text = "0";
            Instruction(game.Tutorial);
            clock = 0;
            Refresh(0,0);
        }

        public void Instruction(int stage)
        {
            hint.gameObject.SetActive(stage != 0);
            notice.text = stage == 1 ? Copy.SlideGuide : Copy.SlideRelease;
        }

        public void ShowPause() => Show(pause);
        public void Resume() => Show(play);

        public void Treat(int amount, bool complete)
        {
            biscuits.text = game.Run.Score.Biscuits.ToString();
            gain.gameObject.SetActive(true);
            gain.text = string.Format(Copy.Gain,amount);
            treatTime = .44f;
            if (complete)
            {
                age = 0;
                bonus.gameObject.SetActive(true);
                award.text = Copy.SlideFeast;
            }
        }

        public void Award(SlideEvent action, int amount)
        {
            bonus.gameObject.SetActive(true);
            age = 0;
            string label = action == SlideEvent.Scrape && game.Run.Spinning ? Copy.Wobble : Copy.SlideAction[(int)action];
            award.text = amount == 0 ? label : string.Format(Copy.SlideBonus,label,amount);
        }

        public void HideDuringLoss() => Show(null);

        public void Finish(bool record)
        {
            Show(result);
            var run = game.Run;
            title.text = record ? Copy.NewHigh : Copy.SlideFinish[(int)run.Loss];
            reason.text = record ? Copy.SlideFinish[(int)run.Loss] : Copy.SlideJumps + "   " + run.Score.Jumps;
            collected.text = Copy.SlideBiscuits + "  " + run.Score.Biscuits + "     ·     " + Copy.SlideRows + "  " + run.Score.FullRows;
            total.text = string.Format(Copy.SlideRecords,(int)run.Distance,run.Score.Points);
            best.text = Copy.High + "    " + string.Format(Copy.SlideRecords,game.Stats.bestDistance,game.Stats.bestScore);
        }

        public void Refresh(float dt,float now)
        {
            if (result.gameObject.activeSelf)
            {
                badge.localScale = Vector3.one * (game.Record ? 1 + .036f * Mathf.Sin(now*8) : 1);
                return;
            }
            if (!play.gameObject.activeSelf) return;
            var run = game.Run;
            if (dt == 0 || (clock -= dt) <= 0)
            {
                clock = .09f;
                if (previousDistance != (int)run.Distance)
                    distance.text = string.Format(Copy.Meters,previousDistance = (int)run.Distance);
                if (previousScore != run.Score.Points)
                    points.text = string.Format(Copy.SlidePoints,previousScore = run.Score.Points);
                if (previousSpeed != (int)(run.Speed*3.6f))
                    speed.text = string.Format(Copy.SlideSpeed,previousSpeed = (int)(run.Speed*3.6f));
                if (previousChain != run.Score.Chain)
                {
                    previousChain = run.Score.Chain;
                    chain.text = Copy.Combo + "  " + previousChain + "   ×" + run.Score.Factor;
                }
                terrain.transform.parent.gameObject.SetActive(run.Icy);
                float turbo = run.Score.TurboLeft, twice = run.Score.DoubleLeft;
                power.transform.parent.gameObject.SetActive(turbo > 0 || twice > 0);
                if (turbo > 0 || twice > 0)
                {
                    string fast = turbo > 0 ? string.Format(Copy.TurboTime,Mathf.CeilToInt(turbo)) : "";
                    string more = twice > 0 ? string.Format(Copy.DoubleTime,Mathf.CeilToInt(twice)) : "";
                    power.text = fast + (turbo > 0 && twice > 0 ? "   ·   " : "") + more;
                }
                if (game.Tutorial == 0)
                {
                    var next = run.Next;
                    float time = (next.Mark - run.Distance) / run.Speed;
                    string cue = next.Style switch
                    {
                        Feature.Branch when time < .82f && !run.Ducking => Copy.DuckNow,
                        Feature.Ramp when time < 1.65f => next.Cable ? Copy.HookRamp : Copy.AimRamp,
                        Feature.Lift when time < 1.55f => next.FreeLane switch
                        {
                            -1 => Copy.SwingLeft, 1 => Copy.SwingRight, _ => Copy.SwingCenter
                        },
                        _ when next.CliffSide != 0 && time < 1.48f => next.CliffSide > 0 ? Copy.CliffRight : Copy.CliffLeft,
                        _ when next.Shot && run.ShotProgress(next) >= 0 && !run.Ducking => Copy.ShotAlert,
                        _ => ""
                    };
                    hint.gameObject.SetActive(cue.Length > 0);
                    if (cue.Length > 0)
                    {
                        notice.text = cue;
                        bonus.gameObject.SetActive(false);
                    }
                }
            }
            if (treatTime > 0)
            {
                treatTime = Mathf.Max(0,treatTime-dt);
                pocket.localScale = Vector3.one * (1 + Mathf.Max(0,treatTime-.27f));
                gain.rectTransform.anchoredPosition = new Vector2(60,-89 - 43*treatTime);
                gain.color = new Color(1,.79f,.24f,Mathf.Clamp01(treatTime*7));
                if (treatTime <= 0) gain.gameObject.SetActive(false);
            }
            if (hint.gameObject.activeSelf)
                notice.rectTransform.anchoredPosition = new Vector2(game.Tutorial == 1 ? 12*Mathf.Sin(4*now) : 0,0);
            if (!bonus.gameObject.activeSelf) return;
            age += dt;
            bonus.localScale = Vector3.one * (1 + Mathf.Max(0,.15f-age));
            bonus.anchoredPosition = new Vector2(0,-153 + age*31);
            if (age >= .96f) bonus.gameObject.SetActive(false);
        }
    }
}
