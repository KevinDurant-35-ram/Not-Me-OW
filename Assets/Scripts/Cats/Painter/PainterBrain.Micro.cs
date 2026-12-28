using SixtyFun.Cats.Sound;
using UnityEngine;

namespace SixtyFun.Cats
{
    /// <summary>
    /// Thirteen teases from his side (CatsConfig.micro). One state, Teased, cut into acts and steps; every act ends by itself within a few seconds.
    /// Whatever ends it, a gag, the clock or a reset, goes through Go() and LeaveMicro() puts everything back.
    /// </summary>
    public partial class PainterBrain
    {
        static MicroPranks N => MicroPranks.Instance;
        public Micro Act { get; private set; } public int MicroStep { get; private set; }
        float mt, ride, hurry, bumpAt, noTea, noPhoto; PlayerCat mby; ToyRadio radio; ToyTea tea; BubbleWrap wrap; bool grabbed, ended; Vector3 mpoint; int lines, bumps; int microFx;
        /// <summary>Seconds per tease this shift (balance diagnostics).</summary>
        public readonly float[] TeaseSpent = new float[13];
        bool Micros => State == PainterState.Teased;
        /// <summary>About his work, and with the nerves to be teased at.</summary>
        public bool Teasable => Reachable && Carrying == null && MS.TimeRemaining > 1.5f;
        /// <summary>Flat on his face over his own laces.</summary>
        public bool Down => Micros && Act == Micro.Laces && MicroStep >= 1;
        public bool Arguing => Micros && Act == Micro.LastWord;

        void Begin(Micro m, PlayerCat by) { Target = null; CurrentGag = null; gagPhase = 0; senses.Blind = false; Go(PainterState.Teased); Act = m; mby = by; body.Halt(); body.Hold(Tool.None); body.ClearStuck(); Next(0); grabbed = ended = false; lines = 0; }
        void Next(int s) { MicroStep = s; mt = 0f; wasClip = -1f; wasName = null; }
        void Speak(string s, Color c, string voice = null, float shout = 0f) { CatsBus.Say(HeadPoint + Vector3.up * 0.7f, s, c); if (voice != null) CatsFoley.Voice(voice, 1f, true); if (shout > 0f) body.Face.Shout(shout); }
        static string Pick(params string[] s) => s[Random.Range(0, s.Length)];

        void LeaveMicro()
        {
            if (Act == Micro.Rider) rideAgain = Mathf.Max(rideAgain, Time.time + 3f); MischiefFx.Stop(microFx); microFx = 0; if (N == null || N.Kit == null) return; N.Tea.PutBack(); N.Photo.Hand(false); foreach (var c in CatsRound.Instance.allCats) if (c != null && c.Riding) c.Dismount(HeadPoint + Vector3.up * 0.2f, -transform.forward * 2.5f + Vector3.up * 3f); body.Face.pupils = 1f;
        }

        /// <summary>After it he goes for this cat if he sees it, or back to work.</summary>
        void AfterTease(PlayerCat c, float within) { if (c != null && c.Free && !c.Innocent && senses.CanSee(c, true) && (c.transform.position - transform.position).magnitude < within) { c.GuiltUntil = Time.time + C.guiltSeconds; StartChase(c); } else Calm(); }

        /// <summary>The rope has burst.</summary>
        public void Exploded() { Speak("ВСЁ!!! ХВАТИТ!!!", new Color(1f, 0.45f, 0.35f), "Painter_Shout", 1f); body.Face.pupils = 0.5f; ended = true; }

        void TickMicro(float dt)
        {
            mt += dt; TeaseSpent[(int)Act] += dt; senses.HasNoise = false; if (t > 14f) { Calm(); return; }
            switch (Act)
            {
                case Micro.LastWord: TickArgue(); break; case Micro.Underfoot: TickUnderfoot(dt); break; case Micro.Scratch: TickScratch(); break; case Micro.Laces: TickTrip(dt); break; case Micro.Slipper: TickSlapped(dt); break;
                case Micro.Tea: TickTea(); break; case Micro.Sneeze: TickSneeze(); break; case Micro.Radio: TickRadio(); break; case Micro.Carton: TickCarton(); break; case Micro.Wrap: TickWrap(); break; case Micro.Rider: TickRider(dt); break; case Micro.Photo: TickPhoto(); break; default: Calm(); break;
            }
            if (Micros) { wasName = body.Clips.Current; wasClip = body.Clips.ClipTime; }
        }

        // ------------------------------------------------------------------ 1. the last word
        /// <summary>His line has had its half a second: a meow now is an answer.</summary>
        public bool YourTurn(PlayerCat c) => Arguing && MicroStep < 3 && c == mby && mt > 0.45f;
        public void Argue(PlayerCat c) { Begin(Micro.LastWord, c); lines = Random.Range(0, 3); Line(); }
        void Line()
        {
            string[][] all = { new[] { "Что ты сказал?!", "Не перебивай!", "Я ТУТ ГЛАВНЫЙ!" }, new[] { "А ну повтори!", "Я тебе не «мяу»!", "Это МОЯ стена!" }, new[] { "Ты мне ещё поговори!", "Тридцать лет стажа!", "Кто из нас маляр?!" } };
            Speak(all[lines][Mathf.Min(2, MicroStep)], MicroStep < 2 ? Soft : Loud, "Painter_Argue", 0.5f); body.Clips.Play("Argue", 0.12f, 1f + 0.18f * MicroStep, MicroStep == 0);
        }
        /// <summary>A meow while he argues. True = it belongs to the argument.</summary>
        public bool Meowed(PlayerCat c)
        {
            if (!Arguing) return false; if (c != mby || MicroStep >= 3 || mt < 0.45f) return true; MischiefFx.Play("last_word", c.transform, Vector3.up * 0.7f, player: c.color); CatsFeel.Hit(HeadPoint, 0.1f + 0.05f * MicroStep);
            Next(MicroStep + 1); if (MicroStep < 3) Line(); else { body.Clips.Play("Speechless", 0.12f, 1.4f, true); CatsFoley.Voice("Painter_Stun", 1f, true); } return true;
        }
        void TickArgue()
        {
            if (mby != null) Turn(mby.transform.position - transform.position, 420f);
            if (MicroStep < 3) { if (mby == null || !mby.Free || (mby.transform.position - transform.position).magnitude > 6f || mt > 1.9f) { Speak(MicroStep == 0 ? "То-то же." : "Вот и поговорили.", Soft, "Painter_Proud"); Go(PainterState.DustOff); dustFor = 0.7f; body.Clips.Play("DustOff", 0.1f, 1.3f, true); } return; }
            if (At("Speechless", 34) && !ended) { CatsBus.Say(HeadPoint + Vector3.up * 0.7f, "…", Soft); N.Tease(Micro.LastWord, mby); } if (body.Clips.Current == "Speechless" && body.Clips.Finished) Calm();
        }

        // ------------------------------------------------------------------ 2. between his feet
        public void Underfoot(PlayerCat c) { Vector3 v = body.Velocity; Begin(Micro.Underfoot, c); slide = Vector3.ClampMagnitude(v, 3.2f); body.Clips.Play("Underfoot", 0.05f, 1f, true); Speak(Pick("Оп! Оп-оп-оп!", "Куда под ноги?!", "Ай! Ой! Уй!"), Loud, "Painter_Whoa", 0.8f); AudioManager.Play(Sfx.StickSwish, transform.position, 0.8f, 1.2f); }
        void TickUnderfoot(float dt)
        {
            slide = Vector3.MoveTowards(slide, Vector3.zero, 3.4f * dt); body.Slide(slide * dt); foreach (int f in new[] { 4, 14, 23 }) if (At("Underfoot", f)) { AudioManager.Play(Sfx.Step, transform.position, 1f, 0.8f); JuiceVfxPool.Play(Vfx.DustPuff, transform.position, Quaternion.identity, null, 0.6f); }
            if (At("Underfoot", 14)) { N.Tease(Micro.Underfoot, mby); if (mby != null) foreach (var z in RenovationZone.All) if (z.IsFloor && z.Clean > 0.02f && mby.Over(z)) { mby.Wreck(z, 0.8f); break; } } if (body.Clips.Finished) AfterTease(mby, 1.9f);
        }

        // ------------------------------------------------------------------ 3. one scratch
        public void OneScratch(PlayerCat c, Vector3 at) { Begin(Micro.Scratch, c); mpoint = at; body.Clips.Play("Twitch", 0.1f, 1f, true); }
        void TickScratch()
        {
            Turn(mpoint - transform.position, 300f); if (At("Twitch", 15)) { Speak("ОДНА.", Soft, "Painter_Hm"); body.Face.pupils = 0.6f; } if (At("Twitch", 27)) { CatsBus.Say(HeadPoint + Vector3.up * 0.7f, "ЦАРАПИНА.", Loud); N.Tease(Micro.Scratch, mby); } if (At("Twitch", 38)) CatsFoley.Voice("Painter_Wail", 1f, true); if (body.Clips.Finished) AfterTease(mby, 5f);
        }

        // ------------------------------------------------------------------ 4. his own laces
        void WatchLaces(float dt)
        {
            if (N == null || N.Laces == null || !N.Laces.Loose) { hurry = 0f; return; } bool runs = State == PainterState.Chase || State == PainterState.FetchRoller; hurry = runs && body.Speed > 4.2f ? hurry + dt : 0f; if (hurry < 0.45f) return;
            var by = N.Laces.By; N.Laces.Done(); Vector3 v = body.Velocity; Begin(Micro.Laces, by); slide = v.normalized * 5.2f; body.Clips.Play("Trip", 0.04f, 1f, true); Speak("ШНУ-У-У!..", Loud, "Painter_Whoa", 1f); AudioManager.Play(Sfx.SlideWhistle, transform.position);
        }
        void TickTrip(float dt)
        {
            if (MicroStep == 0) { slide = Vector3.MoveTowards(slide, Vector3.zero, (mt < 0.43f ? 3f : 12f) * dt); body.Slide(slide * dt); if (!At("Trip", 13)) return; Next(1); AudioManager.Play(Sfx.Thud, transform.position, 1f, 0.6f); JuiceVfxPool.Play(Vfx.DustPuff, transform.position + transform.forward * 0.6f, Quaternion.identity, null, 1.8f); CatsFeel.Hit(transform.position, 0.55f, 0.06f); CatsFoley.Voice("Painter_Oof", 1f, true); N.Tease(Micro.Laces, mby); if (mby != null) CatsBus.Do(Feat.Tripped, mby); return; }
            if (MicroStep == 1) { body.Slide(slide * dt); slide = Vector3.MoveTowards(slide, Vector3.zero, 12f * dt); if (mt > 0.9f && lines != 99) { lines = 99; CatsBus.Say(HeadPoint + Vector3.up * 0.4f, "…шнурки.", Soft); } if (mt < 1.9f) return; lines = 0; Next(2); body.Clips.Play("GetUp", 0.16f, 0.9f, true); return; }
            if (body.Clips.Finished) { immuneUntil = Time.time + 2f; Calm(); }
        }

        // ------------------------------------------------------------------ 5. his own slipper
        public void Slapped(PlayerCat by, Vector3 v)
        {
            if (State == PainterState.Scripted || !CanBeGagged) return; if (Carrying != null) { var c = Carrying; Carrying = null; c.Fly(body.CarrySocket.position, transform.forward * 3f + Vector3.up * 3.5f); } Begin(Micro.Slipper, by); v.y = 0f; slide = v.normalized * 1.8f; body.Clips.Play("Bonk", 0.03f, 1f, true); DemoSound.Play("Slipper_Hit", HeadPoint); JuiceVfxPool.Play(Vfx.Pow, HeadPoint, Quaternion.identity, new Color(1f, 0.85f, 0.3f), 1f); CatsFeel.Hit(HeadPoint, 0.4f, 0.06f); Speak("МОЙ ЖЕ ТАПОК!", Loud, "Painter_Oof", 0.7f); if (by != null) CatsBus.Do(Feat.Parried, by); N.Tease(Micro.Slipper, by);
        }
        void TickSlapped(float dt)
        {
            slide = Vector3.MoveTowards(slide, Vector3.zero, 4f * dt); body.Slide(slide * dt); if (MicroStep == 0) { if (!body.Clips.Finished) return; Next(1); body.Clips.Play("SitDizzy", 0.1f); JuiceVfxPool.Play(Vfx.Dizzy, HeadPoint + Vector3.up * 0.25f, Quaternion.identity, null, 1.2f, 0.7f); return; }
            if (MicroStep == 1) { if (mt < 0.7f) return; Next(2); body.Clips.Play("GetUp", 0.08f, 1.15f, true); return; } if (body.Clips.Finished) { immuneUntil = Time.time + 1.5f; Calm(); }
        }

        // ------------------------------------------------------------------ 7. tea
        /// <summary>Suddenly he is thirsty: a few seconds after a paw has been in it, or once a shift by himself.</summary>
        bool TeaTime()
        {
            if (!MicroPranks.Open(Micro.Tea) || Time.time < noTea || StateTime < 0.5f || M.Taken || !Teasable) return false; tea = N.Tea; if (!tea.Dipped || Time.time - tea.DippedAt < 2.2f) return false; if (body.PathLength(tea.transform.position + tea.transform.forward * 0.6f) > C.microFar) return false;
            Begin(Micro.Tea, tea.By); noTea = Time.time + 6f; Speak(Pick("Чайку бы…", "Перерыв. Чай.", "Заслужил."), Soft, "Painter_Hum"); return true;
        }
        void TickTea()
        {
            Vector3 to = tea.transform.position - transform.position; to.y = 0f;
            if (MicroStep == 0)
            {
                Vector3 stand = tea.transform.position; bool there = body.MoveTo(stand, 5f, 0.85f); if (!there) { body.Locomotion("Hurry"); if (mt > 8f || body.Stuck) { body.ClearStuck(); noTea = Time.time + 8f; Calm(); } return; }
                body.Halt(); if (!Turn(to, 520f) && mt < 9f) { body.Clips.Play("Idle", 0.1f); return; } Next(1); body.Clips.Play("SipTea", 0.14f, 1f, true); grabbed = true; return;
            }
            if (MicroStep == 1)
            {
                if (At("SipTea", 12)) CatsFoley.Voice("Painter_Slurp", 1f, true); if (At("SipTea", 47)) { body.Face.pupils = 0.45f; CatsBus.Say(HeadPoint + Vector3.up * 0.7f, "…", Soft); } if (!body.Clips.Finished) return; Next(2); body.Clips.Play("SpitTea", 0.05f, 1f, true); CatsFoley.Voice("Painter_SpitOut", 1f, true); return;
            }
            if (At("SpitTea", 3)) { Vector3 mouth = body.Head.position + transform.forward * 0.34f; DemoSound.Play("Tea_Spit", mouth); MischiefFx.PlayAt("tea_spit", mouth); JuiceVfxPool.Play(Vfx.SprayMist, mouth, Quaternion.LookRotation(transform.forward + Vector3.down * 0.25f), new Color(0.72f, 0.42f, 0.20f), 1.9f); body.Face.Shout(0.5f, 1.4f); N.Tease(Micro.Tea, mby); foreach (var c in CatsRound.Instance.cats) if (c.Free && (c.transform.position - transform.position).magnitude < 2.3f && Vector3.Angle(transform.forward, c.transform.position - transform.position) < 35f) c.Soak(transform.position); }
            if (At("SpitTea", 14)) CatsBus.Say(HeadPoint + Vector3.up * 0.7f, Pick("ШЕРСТЬ?!", "ТАМ БЫЛА ЛАПА?!"), Loud); if (At("SpitTea", 34)) { grabbed = false; tea.PutBack(); tea.Drunk(); } if (body.Clips.Finished) { tea.Drunk(); Calm(); }
        }

        // ------------------------------------------------------------------ 8. a tail under the nose
        /// <summary>His nose is where a tail can reach it.</summary>
        public bool NoseDown(PlayerCat c)
        {
            if (body.Head.position.y - c.transform.position.y > 1.2f) return false; if (State == PainterState.Gagged) return (CurrentGag == Gag.Slip || CurrentGag == Gag.Bonk) && gagPhase == 1; if (State == PainterState.Charmed) return step == 2 && partner != c; if (State == PainterState.Breakdown) return step == 5 && st > 1f; return Down && MicroStep == 1 || Micros && Act == Micro.Wrap && MicroStep == 1;
        }
        public void Sneezes(PlayerCat c) { if (!NoseDown(c)) return; bool broke = State == PainterState.Breakdown; if (broke) { M.CloseSoon(1.2f); M.Calmed(); } bool gag = State == PainterState.Gagged; Begin(Micro.Sneeze, c); if (gag) immuneUntil = Time.time + C.gagImmunity; body.Clips.Play("Sneeze", 0.18f, 1f, true); CatsFoley.Voice("Painter_AhAh", 1f, true); CatsBus.Say(HeadPoint + Vector3.up * 0.6f, "А… а…", Soft); }
        void TickSneeze()
        {
            if (At("Sneeze", 19)) CatsBus.Say(HeadPoint + Vector3.up * 0.7f, "А-А-А…", Soft);
            if (At("Sneeze", 30))
            {
                Vector3 mouth = body.Head.position + transform.forward * 0.3f; Speak("АПЧХИ!!!", Loud, "Painter_Achoo", 0.5f); MischiefFx.PlayAt("sneeze", mouth); JuiceVfxPool.Play(Vfx.SprayMist, mouth, Quaternion.LookRotation(transform.forward), new Color(0.92f, 0.95f, 0.98f), 1.6f); CatsFeel.Hit(mouth, 0.6f, 0.06f); N.Tease(Micro.Sneeze, mby);
                var w = Wreckage.Wall(transform.position + Vector3.up * 0.6f, 3.2f); if (w != null && mby != null && w.zone.Clean > 0.02f) { mby.Wreck(w.zone, 1.4f); Wreckage.Rip(w, w.Closest(transform.position + transform.forward * 0.8f + Vector3.up * 0.9f), mby, RipSize.Strip); }
                foreach (var c in CatsRound.Instance.cats) { Vector3 d = c.transform.position - transform.position; d.y = 0f; if (c.Free && d.magnitude < 2.6f) c.Push(d.normalized * 7f); }
            }
            if (body.Clips.Finished) Calm();
        }

        // ------------------------------------------------------------------ 9. the radio
        public void RadioCalls(ToyRadio r)
        {
            if (!Teasable || body.PathLength(r.transform.position) > C.microFar) return; radio = r; Begin(Micro.Radio, r.By); Speak(r.Rounds <= 1 ? "Что за мяуканье?!" : r.Rounds == 2 ? "ОПЯТЬ?!" : "НУ ВСЁ. БАТАРЕЙКИ!", r.Rounds <= 1 ? Soft : Loud, "Painter_Argue", 0.5f); body.Clips.Play("ShakeFist", 0.1f, 1.3f, true); N.Tease(Micro.Radio, mby, r.Rounds > 1);
        }
        void TickRadio()
        {
            Vector3 to = radio.transform.position - transform.position; to.y = 0f;
            if (MicroStep == 0) { Turn(to, 400f); if (mt < 0.55f) return; Next(1); return; }
            if (MicroStep == 1)
            {
                if (!body.MoveTo(radio.transform.position, 5.2f, 0.85f)) { body.Locomotion(radio.Rounds > 1 ? "Stomp" : "Hurry"); if (mt > 8f || body.Stuck) { body.ClearStuck(); radio.Off(false); Calm(); } return; }
                body.Halt(); if (!Turn(to, 700f)) return; Next(2); body.Clips.Play("Grab", 0.08f, 1.4f, true); return;
            }
            if (!grabbed && mt > 0.12f) { grabbed = true; radio.Off(radio.Rounds > 2); if (radio.Rounds > 2) CatsBus.Say(HeadPoint + Vector3.up * 0.7f, "Тишина. Наконец-то.", Soft); } if (mt < 0.7f) return; if (radio.Rounds > 2) AfterTease(mby, 3.5f); else Calm();
        }

        // ------------------------------------------------------------------ 10. the box
        public void BoxMoved(ToyCarton b, PlayerCat c)
        {
            Begin(Micro.Carton, c); mpoint = b.transform.position; lines = b.Noticed; body.Clips.Play("Doubt", 0.12f, 1.05f, true); Speak(lines == 1 ? "Она же там стояла?" : lines == 2 ? "…да нет. Показалось." : "ТАК.", lines < 3 ? Soft : Loud, "Painter_Hm"); microFx = MischiefFx.Play("box_doubt", M.Top); N.Tease(Micro.Carton, c, lines > 1);
        }
        void TickCarton()
        {
            var b = N.Carton; if (MicroStep == 0) { Turn(mpoint - transform.position, 300f); if (!body.Clips.Finished) return; if (lines < 3) { Calm(); return; } Next(1); return; }
            if (b.In == null) { Calm(); return; } if (MicroStep == 1) { if (!body.MoveTo(b.transform.position, 3.4f, 0.8f)) { body.Locomotion("Stomp"); if (mt > 6f || body.Stuck) { body.ClearStuck(); Calm(); } return; } body.Halt(); Next(2); body.Clips.Play("Grab", 0.08f, 1.1f, true); return; }
            if (mt < 0.3f) return; var c = b.In; b.Lifted(); Speak("А-ГА!!!", Loud, "Painter_Shout", 0.8f); if (c != null) { c.Untouchable = Time.time + 0.8f; c.GuiltUntil = Time.time + C.guiltSeconds; StartChase(c); } else Calm();
        }
        /// <summary>It ran before his eyes.</summary>
        public void BoxCaught(PlayerCat c) { if (!Teasable) return; c.GuiltUntil = Time.time + C.guiltSeconds; Spot(c); }

        // ------------------------------------------------------------------ 11. just one more bubble
        public void WrapCalls(BubbleWrap w) { if (body.PathLength(w.Middle) > C.microFar) return; wrap = w; Begin(Micro.Wrap, w.By); Speak(Pick("Кто там ЛОПАЕТ?!", "Прекратить хлопки!"), Loud, "Painter_Argue", 0.5f); }
        void TickWrap()
        {
            Vector3 to = wrap.Middle - transform.position; to.y = 0f;
            if (MicroStep == 0) { if (!body.MoveTo(wrap.Middle, 5.2f, 0.75f)) { body.Locomotion("Stomp"); if (mt > 7f || body.Stuck) { body.ClearStuck(); Calm(); } return; } body.Halt(); if (!Turn(to, 520f)) return; Next(1); body.Clips.Play("PopWrap", 0.22f, 0.8f, true); return; }
            if (MicroStep == 1)
            {
                float rate = Mathf.Lerp(0.8f, 1.9f, mt / 3.4f); body.Clips.SetSpeed(rate); if (At("PopWrap", 6) || At("PopWrap", 21)) { bool ok = wrap.Pop(body.Life.RightPalm, 0.7f); if (mt < 0.9f) CatsFoley.Voice("Painter_Hm", 0.8f); else if (Random.value < 0.6f) CatsFoley.Voice("Painter_Bliss", 0.9f); if (!ok) mt = 9f; }
                if (mt > 1.3f && !grabbed) { grabbed = true; CatsBus.Say(HeadPoint + Vector3.up * 0.6f, "…ещё один.", Soft); microFx = MischiefFx.Play("wrap_joy", M.Top); } if (mt < 3.6f) return;
                Next(2); MischiefFx.Stop(microFx); microFx = 0; body.Clips.Play("NoRoller", 0.14f, 1.1f, true); Speak(Pick("Что я делаю со своей жизнью?!", "ТРИДЦАТЬ ЛЕТ СТАЖА!"), Loud, "Painter_Wail", 0.4f); N.Tease(Micro.Wrap, mby); return;
            }
            if (body.Clips.Finished) Calm();
        }

        // ------------------------------------------------------------------ 12. a cat on the hat drives
        public bool ShakeSoon => Micros && Act == Micro.Rider && MicroStep == 1 && mt > C.riderSeconds - 1.4f;
        public void TryRide(PlayerCat c)
        {
            if (!c.Free || c.Grounded || c.FallSpeed > 0.5f || c.Paw.Loot != null || c.Tumbling || State == PainterState.Climb || State == PainterState.Riding || State == PainterState.Scripted || Micros && Act == Micro.Rider || Carrying != null || State == PainterState.Gagged && CurrentGag != Gag.Glue || State == PainterState.Scold || State == PainterState.Breakdown || Time.time < rideAgain) return;
            Vector3 d = c.transform.position - body.Head.position; if (new Vector2(d.x, d.z).magnitude > 0.46f || d.y < -0.05f || d.y > 0.75f) return;
            Begin(Micro.Rider, c); c.Mount(); bumps = 0; ride = 0f; bumpAt = 0f; bumped2 = -9f; body.Clips.Play("HatGrope", 0.1f, 1.2f, true); AudioManager.Play(Sfx.Pop, HeadPoint, 0.8f, 0.8f); JuiceVfxPool.Play(Vfx.DustPuff, HeadPoint, Quaternion.identity, null, 0.7f); CatsFeel.Hit(HeadPoint, 0.3f, 0.05f); Speak(Pick("Шапка потяжелела…", "Кто выключил свет?!"), Soft, "Painter_Lost", 0.4f);
        }
        /// <summary>Walls the driver has found on this ride.</summary>
        public int Bumps => bumps;
        float rideAgain, bumped2; Vector3 steerTo;
        void TickRider(float dt)
        {
            var c = mby; if (c == null || !c.Riding) { rideAgain = Time.time + 4f; if (MicroStep < 2) { body.Clips.Play("ShakeFist", 0.1f, 1f, true); Next(2); } if (body.Clips.Finished) Calm(); return; }
            if (c.Cmd.jump && mt > 0.25f) { rideAgain = Time.time + 6f; c.Dismount(HeadPoint + Vector3.up * 0.25f, c.Steer * 4.5f + Vector3.up * 4.2f); c.Zoom("УЕХАЛ!"); Speak("Кто здесь был?!", Soft, "Painter_Hm"); Go(PainterState.LookAround); body.Clips.Play("LookAround", 0.12f, 1f, true); return; }
            if (MicroStep == 0) { if (mt < 0.7f) return; Next(1); N.Tease(Micro.Rider, c); CatsBus.Do(Feat.Rode, c); return; }
            Vector3 want = c.Steer; float sinceBump = Time.time - bumped2;
            if (sinceBump < 0.55f) { body.Slide(slide * dt); slide = Vector3.MoveTowards(slide, Vector3.zero, 5f * dt); body.Clips.Play("HatGrope", 0.08f, 1.6f); }
            else if (want.sqrMagnitude > 0.05f)
            {
                ride = Mathf.MoveTowards(ride, 3.1f, 5f * dt); transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(want), 240f * dt); body.Clips.Gait("BucketWalk", ride, 0.14f);
                Vector3 was = transform.position; body.Slide(transform.forward * ride * dt); bumpAt = ride > 1.2f && (transform.position - was).magnitude < 0.35f * ride * dt ? bumpAt + dt : 0f;                 // the floor just ends in front of a wall: he marches on the spot
                foreach (var z in RenovationZone.All) if (z.IsFloor && z.Clean > 0.02f && Mathf.Abs(z.WorldBounds.max.y - transform.position.y) < 0.2f && z.WorldBounds.Contains(new Vector3(transform.position.x, z.WorldBounds.center.y, transform.position.z))) { c.Wreck(z, 0.45f * dt); break; }
                if (bumpAt > 0.10f) Bump(c);
            }
            else { ride = Mathf.MoveTowards(ride, 0f, 8f * dt); body.Clips.Play("HatGrope", 0.14f, ShakeSoon ? 1.9f : 1f); }
            if (mt < C.riderSeconds) { if (mt > C.riderSeconds - 1.4f && !grabbed) { grabbed = true; Speak("Это не шапка… это КОТ!", Loud, "Painter_Lost", 0.6f); } return; }
            rideAgain = Time.time + 9f; Next(2); c.Dismount(HeadPoint + Vector3.up * 0.2f, transform.forward * 4.5f + Vector3.up * 3.6f); c.GuiltUntil = Time.time + C.guiltSeconds; Speak("СЛЕЗЬ!!!", Loud, "Painter_Shout", 0.8f); body.Clips.Play("Toss", 0.05f, 1.4f, true); mby = null; ridden = c;
        }
        PlayerCat ridden;
        /// <summary>The driver has found a wall.</summary>
        void Bump(PlayerCat c)
        {
            bumpAt = 0f; bumped2 = Time.time; ride = 0f; slide = -transform.forward * 1.9f; bumps++; Vector3 nose = body.Head.position + transform.forward * 0.3f; AudioManager.Play(Sfx.Thud, nose, 1f, 0.7f); JuiceVfxPool.Play(Vfx.Pow, nose, Quaternion.identity, new Color(1f, 0.85f, 0.3f), 0.9f); CatsFeel.Hit(nose, 0.4f, 0.05f); CatsBus.Say(nose + Vector3.up * 0.5f, bumps == 1 ? "БУМ!" : bumps == 2 ? "БУМ-БУМ!" : "ДА ЧТО ЖЕ ЭТО!", new Color(1f, 0.85f, 0.45f)); CatsFoley.Voice("Painter_Oof", 1f, true); body.Face.Shout(0.4f); c.Punch(2.5f, 0f, 2f, -2f);
            if (bumps > 4) return; var w = Wreckage.Wall(transform.position + Vector3.up * 0.5f + transform.forward * 0.4f, 1.1f); if (w == null || w.zone.Clean < 0.02f) return; c.Wreck(w.zone, 1.1f); Wreckage.Rip(w, w.Closest(nose), c, RipSize.Strip);
        }

        // ------------------------------------------------------------------ 13. a picture for the boss
        bool PhotoTime() { if (!MicroPranks.Open(Micro.Photo) || Time.time < noPhoto || !Teasable) return false; if ((M.LastWall - transform.position).magnitude > 3f) return false; noPhoto = Time.time + C.photoEvery; Begin(Micro.Photo, null); lines = -1; mpoint = M.LastWall; Speak("Фото для начальства!", Soft, "Painter_Proud"); N.Photo.Hand(true); return true; }
        void TickPhoto()
        {
            Vector3 to = mpoint - transform.position; to.y = 0f; Turn(to, 300f);
            if (MicroStep == 0) { body.Clips.Play("PhotoAim", 0.16f, 1f); if (mt < 0.5f && to.magnitude < 1.7f) body.Slide(-to.normalized * 1.7f * Time.deltaTime); int tick = Mathf.FloorToInt((mt - 0.7f) / 0.6f); if (tick != lines && tick >= 0 && tick < 3) { lines = tick; CatsBus.Say(HeadPoint + Vector3.up * 0.75f, (3 - tick) + "…", Soft); AudioManager.Play(Sfx.ClockTick, HeadPoint, 0.8f, 1.2f); } if (mt < 2.5f) return; lines = -1; mby = N.Photo.Shoot(body, transform, mpoint); Next(1); return; }
            if (MicroStep == 1) { body.Clips.Play("PhotoAim", 0.1f, 0.2f); if (mt < 0.55f) return; N.Photo.Hand(false); Next(2); if (mby == null) { Speak("Красота!", Soft, "Painter_Proud"); body.Clips.Play("Admire", 0.12f, 1.6f, true); } else { bool cute = mby.Innocent; Speak(cute ? "Ну… хорошо вышел." : Pick("ОПЯТЬ ТЫ?!", "Это же ОТЧЁТ!"), cute ? Soft : Loud, cute ? "Painter_Coo" : "Painter_Argue", 0.4f); body.Clips.Play(cute ? "Speechless" : "NoRoller", 0.12f, cute ? 1.3f : 1.1f, true); CatsBus.Do(Feat.Posed, mby); N.Tease(Micro.Photo, mby, false, cute ? 1 : 0); } return; }
            if (!body.Clips.Finished) return; if (mby != null && !mby.Innocent) AfterTease(mby, 4f); else Calm();
        }

        // ------------------------------------------------------------------ hands and face
        /// <summary>After the pose of this frame is final (PainterLife): the mug, the camera, the cat on top.</summary>
        public void MicroHands()
        {
            if (!Micros || N == null) return;
            if (Act == Micro.Tea && grabbed && MicroStep > 0) { float tip = MicroStep == 1 ? Mathf.Clamp01((body.Clips.ClipTime * 30f - 14f) / 10f) * (1f - Mathf.Clamp01((body.Clips.ClipTime * 30f - 40f) / 6f)) : 0f; Vector3 palm = body.Life.RightPalm + transform.forward * 0.11f + Vector3.up * 0.05f - transform.right * 0.03f, lips = body.Head.position + body.Head.up * 0.02f + transform.forward * 0.30f; tea.Hold(Vector3.Lerp(palm, lips, 0.6f * tip), transform.rotation * Quaternion.Euler(-62f * tip, 0f, 0f)); }
            if (Act == Micro.Photo && MicroStep < 2) N.Photo.Hold(body.Life.BetweenPalms + transform.forward * 0.10f, transform.rotation);
            if (Act == Micro.Rider && mby != null && mby.Riding) mby.Seat(body.Head.position + Vector3.up * C.riderHeight, transform.rotation, ride);
        }

        bool MimeMicro(CharacterFace f)
        {
            if (!Micros) return false; Vector3? look = mby != null && mby.Free ? mby.Mid : (Vector3?)null; float w = 0.7f;
            switch (Act)
            {
                case Micro.LastWord: f.mood = MicroStep < 3 ? MicroStep < 2 ? Mood.Angry : Mood.Furious : mt < 1.1f ? Mood.Confused : Mood.Grumpy; break;
                case Micro.Underfoot: f.mood = Mood.Alarmed; break;
                case Micro.Scratch: f.mood = mt < 0.5f ? Mood.Triumph : mt < 1.25f ? Mood.Boiling : Mood.Weepy; look = mpoint; break;
                case Micro.Laces: f.mood = MicroStep == 0 ? Mood.Alarmed : MicroStep == 1 ? Mood.Offended : Mood.Grumpy; look = null; break;
                case Micro.Slipper: f.mood = MicroStep < 2 ? Mood.Dizzy : Mood.Offended; look = null; break;
                case Micro.Tea: f.mood = MicroStep < 1 ? Mood.Happy : MicroStep == 1 ? body.Clips.ClipTime < 1.5f ? Mood.Happy : Mood.Alarmed : Mood.Furious; look = null; break;
                case Micro.Sneeze: f.mood = mt < 1f ? Mood.Weepy : mt < 1.2f ? Mood.Furious : Mood.Confused; look = null; break;
                case Micro.Radio: f.mood = radio != null && radio.Rounds > 1 ? Mood.Angry : Mood.Grumpy; look = radio != null ? radio.Point : look; break;
                case Micro.Carton: f.mood = lines < 3 ? Mood.Confused : Mood.Angry; look = N.Carton.Point; break;
                case Micro.Wrap: f.mood = MicroStep == 0 ? Mood.Angry : MicroStep == 1 ? mt < 0.9f ? Mood.Suspicious : Mood.Happy : Mood.Weepy; look = MicroStep < 2 ? wrap.Middle : (Vector3?)null; break;
                case Micro.Rider: f.mood = ShakeSoon ? Mood.Furious : Time.time - bumped2 < 0.7f ? Mood.Dizzy : Mood.Alarmed; look = null; break;
                case Micro.Photo: f.mood = MicroStep < 2 || mby == null ? Mood.Happy : mby.Innocent ? Mood.Melting : Mood.Angry; if (MicroStep < 2) look = mpoint + Vector3.up; break;
            }
            f.lookAt = look; f.lookWeight = w; return true;
        }
    }
}
