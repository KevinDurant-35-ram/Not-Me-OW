using UnityEngine;

namespace SixtyFun
{
    /// <summary>
    /// v9 tone pass (T2 + T4, Docs/Tone_Principle.md): pests are hooligans with character, not victims.
    ///  - after a time-out they come back OFFENDED, not hurt: the washer leaves a fluffy "pompom" that shakes its water
    ///    over the Painter (small revenge), the fridge an ice cap, the basket / closet a striped sock on the head;
    ///  - on every return (and when a raid gets away) they stand their ground for a beat: smirk, taunt line, voice;
    ///  - the CAT, once per shift, swipes the roller out of a working Painter's hand and runs off with it - no renovation
    ///    until you stop it (any stun, trap, glue or grab) or it gets bored and drops it (6 s).
    /// </summary>
    [DefaultExecutionOrder(110)]
    public class PestCharacter : MonoBehaviour, IRoundResettable
    {
        public const float TauntSeconds = 1.4f, CostumeSeconds = 5f, FluffSeconds = 4f, TheftMaxSeconds = 6f, TheftRange = 1.7f;

        public bool HasCostume => costume != null;
        public string CostumeName { get; private set; }
        public bool Fluffed => fluffT > 0f;
        public bool CarryingLoot => loot != null;
        public string LastLine { get; private set; }
        public int Splashes { get; private set; }
        public int Thefts { get; private set; }
        public int LootReturned { get; private set; }

        PestBaseAI pest;
        Transform head;
        GameObject costume, loot;
        float costumeT, fluffT, lootT, fluffK;
        bool stoleThisShift, hasLast;
        ApplianceKind lastAppliance;

        MatchStateController MS => MatchStateController.Instance;

        void Awake()
        {
            pest = GetComponent<PestBaseAI>();
            head = SfUtil.FindDeep(transform, "Head_Pivot");
        }

        void Start() { MS?.RegisterResettable(this); }
        void OnDestroy() { MS?.UnregisterResettable(this); }

        public void ResetForRound(bool full)
        {
            ClearCostume();
            fluffT = 0f; fluffK = 0f;
            if (pest != null && pest.Anim != null) { pest.Anim.BodyScale = Vector3.one; pest.Anim.Smug = 0f; }
            DropLoot(false, true);
            stoleThisShift = false;
            hasLast = false;
        }

        Transform Anchor => head != null ? head : transform;

        Vector3 HeadTop => pest.kind == PestKind.Cat ? new Vector3(0f, 0.145f, 0.02f) : pest.kind == PestKind.Bird ? new Vector3(0f, 0.09f, 0f) : new Vector3(0f, 0.06f, 0f);   // v8 head sizes

        // ------------------------------------------------------------------ T2: time-out aftermath
        /// <summary>Called by the appliance as it lets go (the pest is flying out right now).</summary>
        public void OnLeftAppliance(ApplianceKind kind)
        {
            lastAppliance = kind; hasLast = true;
            var lib = PestCostumeLibrary.Instance;
            switch (kind)
            {
                case ApplianceKind.LaundryBasket:
                case ApplianceKind.Closet:
                    Wear("SOCK", lib != null ? lib.sockHat : null, new Color(0.89f, 0.33f, 0.23f));
                    break;
                case ApplianceKind.Fridge:
                    Wear("ICE", lib != null ? lib.iceCap : null, new Color(0.8f, 0.95f, 1f));
                    break;
                case ApplianceKind.WashingMachine:
                    fluffT = FluffSeconds;   // clean, fluffy, deeply offended "pompom"
                    JuiceVfxPool.Play(Vfx.SoapBubbles, pest.CenterPosition, Quaternion.identity, null, 0.6f);
                    break;
            }
        }

        void Wear(string name, GameObject prefab, Color fallback)
        {
            ClearCostume();
            GameObject go;
            if (prefab != null) go = Instantiate(prefab);
            else
            {
                go = GameObject.CreatePrimitive(name == "ICE" ? PrimitiveType.Cube : PrimitiveType.Capsule);
                go.transform.localScale = name == "ICE" ? new Vector3(0.16f, 0.12f, 0.14f) : new Vector3(0.12f, 0.1f, 0.12f);
                var r = go.GetComponent<Renderer>();
                if (r != null) r.material.color = fallback;
            }
            go.name = "Costume_" + name;
            foreach (var c in go.GetComponentsInChildren<Collider>(true)) Destroy(c);
            foreach (var r in go.GetComponentsInChildren<Renderer>(true)) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            var a = Anchor;
            Vector3 baseScale = go.transform.localScale;
            go.transform.SetParent(a, false);
            float ls = Mathf.Max(0.01f, a.lossyScale.x);
            float size = pest.kind == PestKind.Cat ? 1f : pest.kind == PestKind.Bird ? 0.75f : 0.6f;
            go.transform.localScale = baseScale * size / ls;
            go.transform.localPosition = HeadTop / ls;
            go.transform.localRotation = Quaternion.Euler(0f, 0f, name == "SOCK" ? -18f : 8f);
            SfUtil.SetLayerRecursive(go, a.gameObject.layer);
            costume = go;
            CostumeName = name;
            costumeT = CostumeSeconds;
        }

        void ClearCostume()
        {
            if (costume != null) Destroy(costume);
            costume = null;
            CostumeName = null;
            costumeT = 0f;
        }

        /// <summary>Back in play after a full time-out: smirk + one line, never a whimper (T4).</summary>
        public void OnReturned()
        {
            if (pest == null || pest.isDecoy) return;
            string line = !hasLast ? "NYAH-NYAH!" : lastAppliance == ApplianceKind.WashingMachine ? "HMPH!" : lastAppliance == ApplianceKind.Fridge ? "BRRR... HMPH!"
                        : lastAppliance == ApplianceKind.Closet ? "I'LL BE BACK!" : lastAppliance == ApplianceKind.LaundryBasket ? "NOT FUNNY!" : "WHEEE... HMPH!";
            bool splash = hasLast && lastAppliance == ApplianceKind.WashingMachine;
            hasLast = false;
            Say(line, TauntSeconds);
            if (splash) SplashPainter();
        }

        /// <summary>The raid clock ran out: it got away with it, and it lets you know.</summary>
        public void OnGotAway() { if (pest != null && !pest.isDecoy) Say("NYAH-NYAH!", TauntSeconds + 0.2f); }

        void Say(string line, float seconds)
        {
            LastLine = line;
            pest.StartTaunt(seconds);
            FeelDirector.Popup(pest.CenterPosition + Vector3.up * 0.55f, line, SfUtil.PestColor(pest.kind), 1.05f);
            var voice = pest.kind == PestKind.Cat ? Sfx.CatHiss : pest.kind == PestKind.Bird ? Sfx.PigeonCoo : Sfx.MouseSqueak;
            AudioManager.Play(voice, pest.transform.position, 0.8f, pest.kind == PestKind.Mouse ? 1.25f : 1.05f);
        }

        /// <summary>Washer revenge: the fluffy pest shakes its water off - all over the Painter if close enough.</summary>
        void SplashPainter()
        {
            var ms = MS;
            if (ms == null || ms.painter == null) return;
            Vector3 to = ms.painter.transform.position - pest.transform.position; to.y = 0f;
            JuiceVfxPool.Play(Vfx.WaterGeyser, pest.CenterPosition, Quaternion.LookRotation(to.sqrMagnitude > 0.01f ? to.normalized + Vector3.up * 0.4f : Vector3.up), null, 0.5f);
            AudioManager.Play(Sfx.Splash, pest.transform.position, 0.8f, 1.2f);
            if (to.magnitude > 4.5f) return;
            Splashes++;
            ms.painter.AddTrauma(0.12f);
            FeelDirector.Punch(new Vector2(-0.6f, Random.Range(-0.8f, 0.8f)));
            FeelDirector.Popup(ms.painter.transform.position + to.normalized * -0.6f + Vector3.up * 1.5f, "SPLASH!", new Color(0.55f, 0.85f, 1f), 1.1f);
        }

        // ------------------------------------------------------------------ T4: the roller thief (cat)
        /// <summary>Snatch the Painter's roller right now (tests / scripted moments). Returns false when not possible.</summary>
        public bool DebugSteal()
        {
            var tools = Tools();
            if (tools == null || loot != null || pest == null || pest.kind != PestKind.Cat || pest.State != PestState.Active) return false;
            Steal(tools);
            return true;
        }

        PainterToolSystem Tools() { var ms = MS; return ms != null && ms.painter != null ? ms.painter.GetComponent<PainterToolSystem>() : null; }

        void Steal(PainterToolSystem tools)
        {
            stoleThisShift = true;
            Thefts++;
            tools.SetToolStolen(true);
            var lib = PestCostumeLibrary.Instance;
            GameObject go = lib != null && lib.stolenRoller != null ? Instantiate(lib.stolenRoller) : GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            go.name = "StolenRoller";
            foreach (var c in go.GetComponentsInChildren<Collider>(true)) Destroy(c);
            var a = Anchor;
            go.transform.SetParent(a, false);
            float ls = Mathf.Max(0.01f, a.lossyScale.x);
            go.transform.localScale = Vector3.one * (lib != null && lib.stolenRoller != null ? 0.55f : 0.06f) / ls;
            go.transform.localPosition = new Vector3(0f, -0.02f, 0.1f) / ls;   // clamped in its jaws
            go.transform.localRotation = Quaternion.Euler(0f, 90f, 80f);
            SfUtil.SetLayerRecursive(go, a.gameObject.layer);
            loot = go;
            lootT = TheftMaxSeconds;
            var ms = MS;
            pest.Scare(ms != null && ms.painter != null ? ms.painter.transform.position : transform.position - transform.forward, TheftMaxSeconds);
            GameEventBus.Banner("THE CAT STOLE YOUR ROLLER!", SfUtil.PestColor(PestKind.Cat), 1.15f);
            FeelDirector.Popup(pest.CenterPosition + Vector3.up * 0.5f, "MINE!", SfUtil.PestColor(PestKind.Cat), 1.2f);
            AudioManager.Play(Sfx.Whoosh, null, 0.8f, 1.25f);
            AudioManager.Play(Sfx.CatYowl, pest.transform.position, 0.8f, 1.2f);
        }

        void DropLoot(bool caught, bool silent)
        {
            if (loot == null) return;
            Destroy(loot);
            loot = null;
            LootReturned++;
            var tools = Tools();
            tools?.SetToolStolen(false);
            if (silent) return;
            FeelDirector.Popup(pest.CenterPosition + Vector3.up * 0.5f, caught ? "GOT IT BACK!" : "FINE, TAKE IT!", caught ? new Color(0.55f, 1f, 0.8f) : SfUtil.PestColor(pest.kind), 1.1f);
            AudioManager.Play(Sfx.UiConfirm, null, 0.6f, 1.1f);
            JuiceVfxPool.Play(Vfx.Stars, pest.CenterPosition + Vector3.up * 0.25f);
        }

        void Update()
        {
            var ms = MS;
            if (pest == null || ms == null) return;
            float dt = Time.deltaTime;
            if (loot != null)
            {
                lootT -= dt;
                bool stopped = pest.State != PestState.Active && pest.State != PestState.Skidding;
                if (stopped || !ms.IsLive) DropLoot(stopped && ms.IsLive, !ms.IsLive);
                else if (lootT <= 0f) DropLoot(false, false);
                return;
            }
            if (!ms.IsPlaying || stoleThisShift || pest.kind != PestKind.Cat || pest.isDecoy || pest.State != PestState.Active || pest.TauntRemaining > 0f) return;
            var co = PestCoordinator.Instance;
            if (co == null) return;
            bool raiding = false;
            foreach (var r in co.ActiveRaids) if (r.pest == pest && r.state == RaidState.Raid) { raiding = true; break; }
            if (!raiding) return;
            var tools = Tools();
            if (tools == null || !tools.IsPainting || tools.ToolStolen) return;
            Vector3 d = ms.painter.transform.position - pest.transform.position; d.y = 0f;
            if (d.magnitude < TheftRange && Random.value < dt * 0.8f) Steal(tools);
        }

        void LateUpdate()
        {
            if (pest == null) return;
            float dt = Time.deltaTime;
            if (costume != null)
            {
                costumeT -= dt;
                costume.transform.localRotation = Quaternion.Euler(Mathf.Sin(Time.time * 7f) * 6f, 0f, (CostumeName == "SOCK" ? -18f : 8f) + Mathf.Sin(Time.time * 5f) * 5f);
                if (costumeT <= 0f || pest.State == PestState.Offstage || pest.State == PestState.InAppliance)
                {
                    if (costumeT <= 0f) JuiceVfxPool.Play(Vfx.DustPuff, costume.transform.position, Quaternion.identity, null, 0.35f);
                    ClearCostume();
                }
            }
            if (fluffT > 0f) fluffT -= dt;
            fluffK = Mathf.MoveTowards(fluffK, fluffT > 0f ? 1f : 0f, dt * 3f);
            if (pest.Anim != null)
            {
                pest.Anim.BodyScale = Vector3.LerpUnclamped(Vector3.one, new Vector3(1.28f, 1.16f, 1.28f), Ease.OutBack(fluffK, 1.6f));
                pest.Anim.Smug = Mathf.MoveTowards(pest.Anim.Smug, pest.TauntRemaining > 0f || costume != null ? 1f : 0f, dt * 4f);
            }
        }
    }
}
