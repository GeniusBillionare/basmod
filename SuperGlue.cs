using System;
using System.Collections.Generic;
using System.Reflection;
using ThunderRoad;
using UnityEngine;
using Object = UnityEngine.Object;

namespace SuperGlueNomad
{
    public class GlueSettings : ThunderScript
    {
        public static ModOptionInt[] orbValues = { new ModOptionInt("20", 20), new ModOptionInt("30", 30), new ModOptionInt("40", 40), new ModOptionInt("50 (Default)", 50), new ModOptionInt("70", 70), new ModOptionInt("100", 100) };
        public static ModOptionFloat[] speedValues = { new ModOptionFloat("0.5x", 0.5f), new ModOptionFloat("1x", 1f), new ModOptionFloat("1.5x (Default)", 1.5f), new ModOptionFloat("2x", 2f), new ModOptionFloat("3x", 3f) };
        public static ModOptionFloat[] sizeValues = { new ModOptionFloat("0.5x", 0.5f), new ModOptionFloat("0.75x", 0.75f), new ModOptionFloat("1x (Default)", 1f), new ModOptionFloat("1.5x", 1.5f), new ModOptionFloat("2x", 2f) };
        public static ModOptionInt[] burstValues = { new ModOptionInt("Off", 0), new ModOptionInt("9", 9), new ModOptionInt("18 (Default)", 18), new ModOptionInt("30", 30) };
        public static ModOptionFloat[] lifetimeValues = { new ModOptionFloat("Permanent", 0f), new ModOptionFloat("1 minute", 60f), new ModOptionFloat("5 minutes", 300f), new ModOptionFloat("10 minutes", 600f), new ModOptionFloat("15 minutes", 900f), new ModOptionFloat("30 minutes", 1800f), new ModOptionFloat("1 hour", 3600f), new ModOptionFloat("2 hours", 7200f) };
        public static ModOptionBool[] onOffValues = { new ModOptionBool("Off", false), new ModOptionBool("On", true) };
        public static ModOptionFloat[] heightValues = { new ModOptionFloat("At hand", 0.02f), new ModOptionFloat("Close", 0.035f), new ModOptionFloat("Default", 0.05f), new ModOptionFloat("Further", 0.07f), new ModOptionFloat("Far", 0.09f), new ModOptionFloat("Farthest", 0.12f) };
        public static ModOptionFloat[] gapValues = { new ModOptionFloat("Tight", 0.032f), new ModOptionFloat("Close", 0.04f), new ModOptionFloat("Default", 0.05f), new ModOptionFloat("Wide", 0.06f), new ModOptionFloat("Wider", 0.075f) };
        public static ModOptionBool[] flipValues = { new ModOptionBool("Normal", false), new ModOptionBool("Flipped", true) };

        [ModOption("Wrist Orbs", "How many orbs circle your wrist.", "orbValues", defaultValueIndex = 3)]
        public static int orbs = 50;
        [ModOption("Orb Speed", "How fast the orbs spin.", "speedValues", defaultValueIndex = 2)]
        public static float speed = 1.5f;
        [ModOption("Orb Size", "Size of the orbs.", "sizeValues", defaultValueIndex = 2)]
        public static float size = 1f;
        [ModOption("Glue Burst", "Droplets that spray out when glue lands.", "burstValues", defaultValueIndex = 2)]
        public static int burst = 18;
        [ModOption("Spin Direction", "Flip which way the ring spins.", "flipValues")]
        public static bool flip = false;
        [ModOption("Glue Lifetime", "How long glue lasts before it dissolves.", "lifetimeValues", defaultValueIndex = 0)]
        public static float lifetime = 0f;
        [ModOption("Glued Items Never Despawn", "Stops the game from despawning anything that is glued.", "onOffValues", defaultValueIndex = 1)]
        public static bool noDespawn = true;
        [ModOption("Glue Live NPCs", "Knocks a standing NPC off balance when you glue it, so the glue can hold.", "onOffValues", defaultValueIndex = 1)]
        public static bool liveNpc = true;
        [ModOption("Ring Gap", "Space between the orb ring and your wrist.", "gapValues", defaultValueIndex = 2)]
        public static float gap = 0.05f;
        [ModOption("Ignore Menus", "Does not change glue mode while a menu or book is open near you.", "onOffValues", defaultValueIndex = 1)]
        public static bool menuGuard = true;
        [ModOption("Orb Height", "How far up the wrist the orbs sit.", "heightValues", defaultValueIndex = 2)]
        public static float height = 0.05f;
    }

    public static class Cfg
    {
        public static bool Persist { get { return false; } }
        public static int Orbs { get { try { return Math.Max(0, Math.Min(100, GlueSettings.orbs)); } catch { return 50; } } }
        public static float Speed { get { try { return GlueSettings.speed; } catch { return 1.5f; } } }
        public static float Size { get { try { return GlueSettings.size; } catch { return 1f; } } }
        public static int Burst { get { try { return Math.Max(0, GlueSettings.burst); } catch { return 18; } } }
        public static bool Flip { get { try { return GlueSettings.flip; } catch { return false; } } }
        public static float Lifetime { get { try { return GlueSettings.lifetime; } catch { return 0f; } } }
        public static bool NoDespawn { get { try { return GlueSettings.noDespawn; } catch { return true; } } }
        public static bool LiveNpc { get { try { return GlueSettings.liveNpc; } catch { return true; } } }
        public static float RingGap { get { try { return GlueSettings.gap; } catch { return 0.05f; } } }
        public static bool MenuGuard { get { try { return GlueSettings.menuGuard; } catch { return true; } } }
        public static float RingHeight { get { try { return GlueSettings.height; } catch { return 0.05f; } } }
    }

    public class SpellSuperGlue : SpellCastCharge
    {
        public static readonly bool[] equipped = new bool[2];
        private int slot = -1;

        public override void Load(SpellCaster caster)
        {
            base.Load(caster);
            object hand = GlueManager.Read(spellCaster, "ragdollHand");
            object side = GlueManager.Read(hand, "side");
            if (side == null) return;
            slot = side.ToString() == "Left" ? 0 : 1;
            equipped[slot] = true;
            GlueManager.Ensure();
        }

        public override void Unload()
        {
            if (slot >= 0) equipped[slot] = false;
            slot = -1;
            base.Unload();
        }

        // Trigger is read by GlueManager, so the spell never charges or casts
        public override void Fire(bool active) { }
    }

    public class Bond
    {
        public Joint joint;
        public Rigidbody a;
        public Rigidbody b;
        public bool world;      // glued to the map, so there is no second body
        public bool ball;
        public float born;
        public bool watchA, watchB, kinA, kinB;
        public string id;
        public string level;
        public Vector3 worldPos;
        public Quaternion worldRot;
        public Vector3 relPos;
        public Quaternion relRot;
        public Vector3 anchor;
        public Vector3 connectedAnchor;
    }

    public class Saved
    {
        public string id;
        public string level;
        public Vector3 pos;
        public Quaternion rot;
        public Vector3 point;
        public bool ball;
    }

    public class Puff
    {
        public GameObject obj;
        public Vector3 vel;
        public float size;
        public float born;
    }

    public class HandState
    {
        public bool wasPressed;
        public bool startedEmpty;
        public float pressedAt;
        public GameObject ring;
        public GameObject[] dots;
        public GameObject psObj;
        public ParticleSystem ps;
        public bool psFailed;
        public float dir = 1f;
    }

    public class GlueManager : MonoBehaviour
    {
        public const int Strong = 0;
        public const int Weak = 1;
        public const int Unglue = 2;
        private const int DotMax = 60;
        private static Material[] mats;
        private readonly List<Saved> saved = new List<Saved>();
        private readonly HashSet<Rigidbody> heldNow = new HashSet<Rigidbody>();
        private bool fileLoaded;
        private Component glueHand;
        private float nextProtect;
        private Type guardType;
        private readonly List<FieldInfo> guardFlags = new List<FieldInfo>();
        private FieldInfo guardTouch;
        private Type breakableType;
        private Type itemType;
        private Type levelType;
        private float nextRestore;
        private readonly List<Puff> puffs = new List<Puff>();
        private readonly System.Random rng = new System.Random();

        private int mode = Strong;
        private readonly List<Bond> bonds = new List<Bond>();
        private readonly HandState[] hands = { new HandState(), new HandState() };
        private Type playerType;
        private Type creatureType;
        private Type controlType;
        private bool logged;
        private static GameObject host;

        public static void Ensure()
        {
            if (host != null) return;
            host = new GameObject("SuperGlueHost");
            Object.DontDestroyOnLoad(host);
            host.AddComponent(typeof(GlueManager));
        }

        private void Update()
        {
            try
            {
                try { Clean(); }
                catch (Exception e) { Debug.Log("[SuperGlue] clean " + e.Message); Purge(); }
                UpdatePuffs();
                if (!fileLoaded) LoadFile();
                Restore();
                Protect();

                if (playerType == null) playerType = FindType("ThunderRoad.Player");
                if (controlType == null) controlType = FindType("ThunderRoad.PlayerControl");
                if (playerType == null || controlType == null) return;

                object player = ReadStatic(playerType, "local");
                object creature = player == null ? null : Read(player, "creature");
                if (creature == null) return;

                heldNow.Clear();
                hands[0].dir = Cfg.Flip ? 1f : -1f;
                hands[1].dir = Cfg.Flip ? -1f : 1f;
                UpdateHand(Read(creature, "handLeft") as Component, hands[0], SpellSuperGlue.equipped[0]);
                UpdateHand(Read(creature, "handRight") as Component, hands[1], SpellSuperGlue.equipped[1]);
            }
            catch (Exception e)
            {
                if (!logged) Debug.Log("[SuperGlue] " + e);
                logged = true;
            }
        }

        private void UpdateHand(Component hand, HandState state, bool hasSpell)
        {
            if (hand != null)
            {
                Component hc = Read(hand, "grabbedHandle") as Component;
                Rigidbody hb = hc == null ? null : hc.GetComponentInParent(typeof(Rigidbody)) as Rigidbody;
                if (hb != null) heldNow.Add(hb);
            }
            if (hand == null || !hasSpell)
            {
                state.wasPressed = false;
                state.startedEmpty = false;
                ShowRing(state, false);
                return;
            }
            DrawRing(hand, state);

            bool pressed = IsTriggerPressed(hand);
            object handle = Read(hand, "grabbedHandle");
            Component handleComponent = handle as Component;
            bool empty = handleComponent == null;

            // Telekinesis uses the trigger too, so never glue or change mode while it is in use
            if (Telekinesis(hand))
            {
                state.wasPressed = pressed;
                return;
            }

            if (pressed && !state.wasPressed)
            {
                state.startedEmpty = empty;
                state.pressedAt = Time.time;
            }

            // Quick tap with an empty hand changes the mode
            if (!pressed && state.wasPressed && state.startedEmpty && empty && Time.time - state.pressedAt < 0.3f && !MenuOpen(hand))
                mode = (mode + 1) % 3;

            state.wasPressed = pressed;
            if (!pressed || empty) return;

            // Works for items and for NPC body parts
            Rigidbody body = handleComponent.GetComponentInParent(typeof(Rigidbody)) as Rigidbody;
            if (body == null) return;

            if (mode == Unglue)
            {
                Release(body);
                return;
            }

            glueHand = hand;
            TrySelfGlue(body);

            GlueContact contact = body.gameObject.GetComponent(typeof(GlueContact)) as GlueContact;
            if (contact == null) contact = body.gameObject.AddComponent(typeof(GlueContact)) as GlueContact;
            contact.manager = this;
            contact.body = body;
            contact.armedUntil = Time.time + 0.15f;
        }

        public void Glue(Rigidbody body, Rigidbody other, Vector3 point)
        {
            if (mode == Unglue || body == null || body == other) return;
            if (IsTk(body) || (other != null && IsTk(other))) return;
            if (other != null && playerType != null && other.GetComponentInParent(playerType) != null) return;

            foreach (Bond bond in bonds)
                if ((bond.a == body && bond.b == other) || (bond.a == other && bond.b == body)) return;

            Bond made = new Bond();
            made.a = body;
            made.b = other;
            made.world = other == null;
            made.ball = mode == Weak;
            made.anchor = body.transform.InverseTransformPoint(point);
            made.connectedAnchor = other == null ? point : other.transform.InverseTransformPoint(point);
            made.born = Time.time;
            made.id = ItemId(body);
            made.level = LevelId();
            made.worldPos = body.transform.position;
            made.worldRot = body.transform.rotation;
            if (other != null)
            {
                made.relPos = other.transform.InverseTransformPoint(body.transform.position);
                made.relRot = Quaternion.Inverse(other.transform.rotation) * body.transform.rotation;
            }
            made.watchA = !InCreature(body);
            made.kinA = body.isKinematic;
            made.watchB = other != null && !InCreature(other);
            made.kinB = other != null && other.isKinematic;
            Attach(made);
            bonds.Add(made);
            if (made.world && Cfg.Persist && made.id != null && IsHome(made.level))
            {
                Saved rec = new Saved();
                rec.id = made.id; rec.level = made.level; rec.pos = made.worldPos; rec.rot = made.worldRot;
                rec.point = point; rec.ball = made.ball;
                saved.Add(rec);
                SaveFile();
            }
            Burst(point);
            // Only knock an NPC down when it is glued to the map or to another body, never when an item is glued to it
            bool partnerIsBody = other == null || InCreature(other);
            if (Cfg.LiveNpc)
            {
                if (partnerIsBody) Unstand(body);
                if (other != null && InCreature(body)) Unstand(other);
            }
        }

        private static void Attach(Bond bond)
        {
            ConfigurableJoint joint = bond.a.gameObject.AddComponent(typeof(ConfigurableJoint)) as ConfigurableJoint;
            joint.autoConfigureConnectedAnchor = false;
            joint.connectedBody = bond.b;
            joint.anchor = bond.anchor;
            joint.connectedAnchor = bond.connectedAnchor;
            joint.xMotion = ConfigurableJointMotion.Locked;
            joint.yMotion = ConfigurableJointMotion.Locked;
            joint.zMotion = ConfigurableJointMotion.Locked;
            if (!bond.ball)
            {
                joint.angularXMotion = ConfigurableJointMotion.Locked;
                joint.angularYMotion = ConfigurableJointMotion.Locked;
                joint.angularZMotion = ConfigurableJointMotion.Locked;
            }
            joint.breakForce = float.PositiveInfinity;
            joint.breakTorque = float.PositiveInfinity;
            joint.projectionMode = JointProjectionMode.PositionAndRotation;
            int level = 5; // always max
            joint.projectionDistance = 0.02f / level;
            joint.projectionAngle = 2f / level;
            if (bond.watchA)
            {
                bond.a.solverIterations = 8 + level * 12;
                bond.a.solverVelocityIterations = 2 + level * 3;
            }
            if (bond.b != null && bond.watchB)
            {
                bond.b.solverIterations = 8 + level * 12;
                bond.b.solverVelocityIterations = 2 + level * 3;
            }
            bond.joint = joint;
        }

        private void Release(Rigidbody body)
        {
            for (int i = bonds.Count - 1; i >= 0; i--)
            {
                if (bonds[i].a != body && bonds[i].b != body) continue;
                Forget(bonds[i]);
                if (bonds[i].joint != null) Object.Destroy(bonds[i].joint);
                bonds.RemoveAt(i);
            }
        }

        // Drop bonds whose objects despawned, and remake any joint something else removed
        private void Clean()
        {
            for (int i = bonds.Count - 1; i >= 0; i--)
            {
                Bond bond = bonds[i];
                bool alive = bond.a != null && bond.a.gameObject.activeInHierarchy
                    && (bond.world || (bond.b != null && bond.b.gameObject.activeInHierarchy));
                if (alive && Broken(bond)) alive = false;
                if (alive && Cfg.Lifetime > 0f && Time.time - bond.born > Cfg.Lifetime) alive = false;
                if (alive)
                {
                    if (bond.joint == null) Attach(bond);
                    Enforce(bond);
                    continue;
                }
                Forget(bond);
                DespawnBroken(bond.a);
                DespawnBroken(bond.b);
                if (bond.joint != null) Object.Destroy(bond.joint);
                bonds.RemoveAt(i);
            }
        }

        // Stiff glue cannot separate: world glue is frozen in place and any drift is snapped back
        private void Enforce(Bond bond)
        {
            if (bond.ball) return;
            // Snapping NPC limbs back every frame made them spasm
            if (!bond.watchA || (bond.b != null && !bond.watchB)) return;
            bool held = heldNow.Contains(bond.a) || (bond.b != null && heldNow.Contains(bond.b));
            if (held) return;
            Vector3 pos;
            Quaternion rot;
            if (bond.world)
            {
                pos = bond.worldPos;
                rot = bond.worldRot;
            }
            else
            {
                pos = bond.b.transform.TransformPoint(bond.relPos);
                rot = bond.b.transform.rotation * bond.relRot;
            }
            Vector3 p = bond.a.transform.position;
            float dx = p.x - pos.x, dy = p.y - pos.y, dz = p.z - pos.z;
            if (dx * dx + dy * dy + dz * dz > 0.0016f)
            {
                bond.a.transform.position = pos;
                bond.a.transform.rotation = rot;
                bond.a.velocity = new Vector3(0f, 0f, 0f);
                bond.a.angularVelocity = new Vector3(0f, 0f, 0f);
            }
        }

        private void Forget(Bond bond)
        {
            Unguard(bond.a, bond);
            Unguard(bond.b, bond);
            if (!Cfg.Persist || !bond.world || bond.id == null) return;
            for (int i = saved.Count - 1; i >= 0; i--)
            {
                Saved r = saved[i];
                float dx = r.pos.x - bond.worldPos.x, dy = r.pos.y - bond.worldPos.y, dz = r.pos.z - bond.worldPos.z;
                if (r.id == bond.id && r.level == bond.level && dx * dx + dy * dy + dz * dz < 0.01f) saved.RemoveAt(i);
            }
            SaveFile();
        }

        private string ItemId(Rigidbody body)
        {
            if (itemType == null) itemType = FindType("ThunderRoad.Item");
            if (itemType == null) return null;
            Component item = body.gameObject.GetComponent(itemType);
            object data = item == null ? null : Read(item, "data");
            object id = data == null ? null : Read(data, "id");
            return id == null ? null : id.ToString();
        }

        // Other levels clear their items, so only the Home is saved
        private static bool IsHome(string level)
        {
            return level != null && level.ToLowerInvariant().Contains("home");
        }

        private string LevelId()
        {
            if (levelType == null) levelType = FindType("ThunderRoad.Level");
            if (levelType == null) return null;
            object data = Read(ReadStatic(levelType, "current"), "data");
            object id = data == null ? null : Read(data, "id");
            return id == null ? null : id.ToString();
        }

        private static string Path_() { return Application.persistentDataPath + "/SuperGlueSaved.txt"; }
        private static string F(float v) { return v.ToString("R", System.Globalization.CultureInfo.InvariantCulture); }
        private static float P(string v) { return float.Parse(v, System.Globalization.CultureInfo.InvariantCulture); }

        private void SaveFile()
        {
            try
            {
                List<string> lines = new List<string>();
                foreach (Saved r in saved)
                    lines.Add(string.Join("|", new string[] { r.id, r.level, F(r.pos.x), F(r.pos.y), F(r.pos.z), F(r.rot.x), F(r.rot.y), F(r.rot.z), F(r.rot.w), F(r.point.x), F(r.point.y), F(r.point.z), r.ball ? "1" : "0" }));
                System.IO.File.WriteAllLines(Path_(), lines.ToArray());
            }
            catch (Exception e) { Debug.Log("[SuperGlue] save failed " + e.Message); }
        }

        private void LoadFile()
        {
            fileLoaded = true;
            try
            {
                if (!System.IO.File.Exists(Path_())) return;
                foreach (string line in System.IO.File.ReadAllLines(Path_()))
                {
                    string[] t = line.Split('|');
                    if (t.Length < 13) continue;
                    Saved r = new Saved();
                    r.id = t[0]; r.level = t[1];
                    r.pos = new Vector3(P(t[2]), P(t[3]), P(t[4]));
                    r.rot = new Quaternion(P(t[5]), P(t[6]), P(t[7]), P(t[8]));
                    r.point = new Vector3(P(t[9]), P(t[10]), P(t[11]));
                    r.ball = t[12] == "1";
                    saved.Add(r);
                }
            }
            catch (Exception e) { Debug.Log("[SuperGlue] load failed " + e.Message); }
        }

        // Re-glue saved items once the game has put them back in the level
        private void Restore()
        {
            if (!Cfg.Persist || saved.Count == 0 || Time.time < nextRestore) return;
            nextRestore = Time.time + 2f;
            if (itemType == null) itemType = FindType("ThunderRoad.Item");
            string level = LevelId();
            if (!IsHome(level) || itemType == null) return;
            foreach (UnityEngine.Object found in UnityEngine.Object.FindObjectsOfType(itemType))
            {
                Component item = (Component)found;
                Rigidbody body = item.gameObject.GetComponent(typeof(Rigidbody)) as Rigidbody;
                if (body == null || !body.gameObject.activeInHierarchy) continue;
                bool already = false;
                foreach (Bond b in bonds) if (b.a == body) already = true;
                if (already) continue;
                string id = ItemId(body);
                Vector3 p = body.transform.position;
                foreach (Saved r in saved)
                {
                    float dx = p.x - r.pos.x, dy = p.y - r.pos.y, dz = p.z - r.pos.z;
                    if (r.id != id || r.level != level || dx * dx + dy * dy + dz * dz > 0.25f) continue;
                    body.transform.position = r.pos;
                    body.transform.rotation = r.rot;
                    Bond made = new Bond();
                    made.a = body; made.b = null; made.world = true; made.ball = r.ball;
                    made.id = id; made.level = level; made.worldPos = r.pos; made.worldRot = r.rot;
                    made.anchor = body.transform.InverseTransformPoint(r.point);
                    made.connectedAnchor = r.point;
                    Attach(made);
                    bonds.Add(made);
                    break;
                }
            }
        }

        private bool Telekinesis(Component hand)
        {
            object tk = Read(Read(hand, "caster"), "telekinesis");
            return tk != null && Read(tk, "catchedHandle") != null;
        }

        private bool IsTk(Rigidbody body)
        {
            if (itemType == null) itemType = FindType("ThunderRoad.Item");
            Component item = itemType == null ? null : body.gameObject.GetComponent(itemType);
            object flag = item == null ? null : Read(item, "isTelekinesisGrabbed");
            return flag is bool && (bool)flag;
        }

        // A menu or book near you shows up as an active world-space canvas
        private bool menuOpen;
        private float nextMenuCheck;
        private Type canvasType;

        private bool MenuOpen(Component hand)
        {
            if (!Cfg.MenuGuard) return false;
            if (Time.time < nextMenuCheck) return menuOpen;
            nextMenuCheck = Time.time + 0.3f;
            menuOpen = false;
            if (canvasType == null) canvasType = FindType("UnityEngine.Canvas");
            if (canvasType == null) return false;
            Vector3 h = hand.transform.position;
            foreach (UnityEngine.Object o in UnityEngine.Object.FindObjectsOfType(canvasType))
            {
                Component canvas = o as Component;
                if (canvas == null) continue;
                object active = Read(canvas, "isActiveAndEnabled");
                object mode = Read(canvas, "renderMode");
                if (!(active is bool) || !(bool)active || mode == null || mode.ToString() != "WorldSpace") continue;
                Vector3 p = canvas.transform.position;
                float dx = p.x - h.x, dy = p.y - h.y, dz = p.z - h.z;
                if (dx * dx + dy * dy + dz * dz < 6.25f) { menuOpen = true; break; }
            }
            return menuOpen;
        }

        private void DespawnBroken(Rigidbody body)
        {
            try
            {
                if (body == null || !IsBroken(body)) return;
                if (itemType == null) itemType = FindType("ThunderRoad.Item");
                Component item = itemType == null ? null : body.gameObject.GetComponent(itemType);
                if (item == null) return;
                MethodInfo despawn = item.GetType().GetMethod("Despawn", Type.EmptyTypes);
                if (despawn != null) despawn.Invoke(item, null);
            }
            catch { }
        }

        private bool InCreature(Rigidbody body)
        {
            if (creatureType == null) creatureType = FindType("ThunderRoad.Creature");
            return creatureType != null && body.GetComponentInParent(creatureType) != null;
        }

        // A glued plate that breaks is replaced by pieces, which used to pin the other object in place
        private bool Broken(Bond bond)
        {
            if (bond.watchA && bond.a.isKinematic != bond.kinA) return true;
            if (bond.watchB && bond.b != null && bond.b.isKinematic != bond.kinB) return true;
            return IsBroken(bond.a) || IsBroken(bond.b);
        }

        private bool IsBroken(Rigidbody body)
        {
            if (body == null) return false;
            if (breakableType == null) breakableType = FindType("ThunderRoad.Breakable");
            if (breakableType == null) return false;
            Component breakable = body.gameObject.GetComponent(breakableType);
            if (breakable == null) return false;
            object broken = Read(breakable, "isBroken");
            return broken is bool && (bool)broken;
        }

        // Drops any bond whose object no longer exists, so one bad bond cannot stall the rest
        private void Purge()
        {
            for (int i = bonds.Count - 1; i >= 0; i--)
            {
                Bond bond = bonds[i];
                if (bond.a != null && (bond.world || bond.b != null) && bond.joint != null) continue;
                if (bond.joint != null) Object.Destroy(bond.joint);
                bonds.RemoveAt(i);
            }
        }

        // Knock a standing NPC off balance so its limbs follow the glue
        private void Unstand(Rigidbody body)
        {
            try
            {
                if (body == null) return;
                if (creatureType == null) creatureType = FindType("ThunderRoad.Creature");
                if (creatureType == null) return;
                Component creature = body.GetComponentInParent(creatureType);
                if (creature == null || (playerType != null && body.GetComponentInParent(playerType) != null)) return;
                object ragdoll = Read(creature, "ragdoll");
                if (ragdoll == null) return;
                foreach (MethodInfo m in ragdoll.GetType().GetMethods())
                {
                    if (m.Name != "SetState") continue;
                    ParameterInfo[] ps = m.GetParameters();
                    if (ps.Length == 0 || !ps[0].ParameterType.IsEnum) continue;
                    object[] args = new object[ps.Length];
                    args[0] = Enum.Parse(ps[0].ParameterType, Enum.IsDefined(ps[0].ParameterType, "Inert") ? "Inert" : "Destabilized");
                    for (int i = 1; i < ps.Length; i++)
                        args[i] = ps[i].IsOptional ? Type.Missing : (ps[i].ParameterType.IsValueType ? Activator.CreateInstance(ps[i].ParameterType) : null);
                    m.Invoke(ragdoll, args);
                    return;
                }
            }
            catch (Exception e) { Debug.Log("[SuperGlue] unstand " + e.Message); }
        }

        // Limbs of one NPC rarely touch each other, so glue by closeness instead
        private void TrySelfGlue(Rigidbody body)
        {
            if (mode == Unglue) return;
            if (creatureType == null) creatureType = FindType("ThunderRoad.Creature");
            if (creatureType == null) return;
            Component owner = body.GetComponentInParent(creatureType);
            if (owner == null || (playerType != null && body.GetComponentInParent(playerType) != null)) return;

            Collider[] mine = CollidersOf(body);
            foreach (Component c in owner.GetComponentsInChildren(typeof(Rigidbody)))
            {
                Rigidbody other = c as Rigidbody;
                if (other == null || other == body || Linked(body, other)) continue;
                Vector3 mid = new Vector3(0f, 0f, 0f);
                float best = 1000f;
                foreach (Collider a in mine)
                    foreach (Collider b in CollidersOf(other))
                    {
                        Vector3 pa = a.ClosestPoint(b.bounds.center);
                        Vector3 pb = b.ClosestPoint(pa);
                        float dx = pa.x - pb.x, dy = pa.y - pb.y, dz = pa.z - pb.z;
                        float d2 = dx * dx + dy * dy + dz * dz;
                        if (d2 < best) { best = d2; mid = new Vector3((pa.x + pb.x) * 0.5f, (pa.y + pb.y) * 0.5f, (pa.z + pb.z) * 0.5f); }
                    }
                if (best < 0.0016f) Glue(body, other, mid);
            }
        }

        private static Collider[] CollidersOf(Rigidbody body)
        {
            List<Collider> list = new List<Collider>();
            foreach (Component c in body.GetComponentsInChildren(typeof(Collider)))
            {
                Collider col = c as Collider;
                if (col != null && col.GetComponentInParent(typeof(Rigidbody)) == body) list.Add(col);
            }
            return list.ToArray();
        }

        // Ragdoll neighbours (hand and forearm) are already joined, so they do not count
        private static bool Linked(Rigidbody a, Rigidbody b)
        {
            foreach (Component c in a.gameObject.GetComponents(typeof(Joint)))
                if (((Joint)c).connectedBody == b) return true;
            foreach (Component c in b.gameObject.GetComponents(typeof(Joint)))
                if (((Joint)c).connectedBody == a) return true;
            return false;
        }

        // Despawn protection: the game's Item has a disallowDespawn flag
        private void Protect()
        {
            if (!Cfg.NoDespawn || Time.time < nextProtect) return;
            nextProtect = Time.time + 2f;
            foreach (Bond bond in bonds)
            {
                Guard(bond.a, true);
                Guard(bond.b, true);
            }
        }

        private void Unguard(Rigidbody body, Bond leaving)
        {
            if (body == null) return;
            foreach (Bond b in bonds)
                if (b != leaving && (b.a == body || b.b == body)) return;
            Guard(body, false);
        }

        private void Guard(Rigidbody body, bool on)
        {
            try
            {
                if (body == null) return;
                if (itemType == null) itemType = FindType("ThunderRoad.Item");
                if (itemType == null) return;
                Component item = body.gameObject.GetComponent(itemType);
                if (item == null) return;
                // Breakables clean themselves up when they break, and protecting them left an invisible copy behind
                if (breakableType == null) breakableType = FindType("ThunderRoad.Breakable");
                if (on && breakableType != null && body.gameObject.GetComponent(breakableType) != null) return;
                if (guardType != itemType)
                {
                    guardType = itemType;
                    guardFlags.Clear();
                    for (Type t = itemType; t != null; t = t.BaseType)
                        foreach (FieldInfo f in t.GetFields(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly))
                        {
                            string n = f.Name.ToLowerInvariant();
                            if (f.FieldType == typeof(bool) && n == "disallowdespawn")
                                guardFlags.Add(f);
                            if (f.FieldType == typeof(float) && n == "lastinteractiontime") guardTouch = f;
                        }
                }
                foreach (FieldInfo f in guardFlags) f.SetValue(item, on);
                if (on && guardTouch != null) guardTouch.SetValue(item, Time.time);
            }
            catch (Exception e) { Debug.Log("[SuperGlue] guard " + e.Message); }
        }

        private void RemoveAll()
        {
            foreach (Bond bond in bonds)
                if (bond.joint != null) Object.Destroy(bond.joint);
            bonds.Clear();
        }

        private bool IsTriggerPressed(Component hand)
        {
            object side = Read(hand, "side");
            if (side == null) return false;
            MethodInfo getHand = controlType.GetMethod("GetHand", new Type[] { side.GetType() });
            if (getHand == null) return false;
            object input = getHand.Invoke(null, new object[] { side });
            if (input == null) return false;
            object value = Read(input, "usePressed");
            return value is bool && (bool)value;
        }

        private void DrawRing(Component hand, HandState state)
        {
            if (!EnsureMaterials()) return;
            if (state.psFailed && (state.dots == null || state.dots[0] == null))
            {
                if (state.ring == null) { state.ring = new GameObject("SuperGlueRing"); Object.DontDestroyOnLoad(state.ring); }
                state.dots = new GameObject[DotMax];
                for (int i = 0; i < DotMax; i++) state.dots[i] = MakeQuad();
            }

            Material look = mats[mode];
            if (state.psFailed) ShowRing(state, true);

            Vector3 center = hand.transform.position;
            Vector3 axis = hand.transform.forward;
            Component arm = Read(hand, "lowerArmPart") as Component;
            if (arm != null)
            {
                Vector3 from = arm.transform.position;
                axis = Normalize(new Vector3(center.x - from.x, center.y - from.y, center.z - from.z));
            }

            center = new Vector3(center.x - axis.x * Cfg.RingHeight, center.y - axis.y * Cfg.RingHeight, center.z - axis.z * Cfg.RingHeight); // move from the palm back to the wrist
            if (!state.psFailed)
            {
                try { ParticleRing(state, center, axis); }
                catch (Exception e) { state.psFailed = true; Debug.Log("[SuperGlue] particles " + e.Message); if (state.psObj != null) Object.Destroy(state.psObj); }
                return;
            }
            Vector3 helper = Math.Abs(axis.y) < 0.9f ? new Vector3(0f, 1f, 0f) : new Vector3(1f, 0f, 0f);
            Vector3 u = Normalize(Cross(axis, helper));
            Vector3 v = Cross(axis, u);

            int count = Cfg.Orbs;
            for (int i = 0; i < DotMax; i++)
            {
                if (i >= count)
                {
                    state.dots[i].SetActive(false);
                    continue;
                }
                state.dots[i].SetActive(true);
                int band = i % 2;
                double angle = i * Math.PI * 2.0 / count * 2.0 + Time.time * 6.0 * Cfg.Speed * state.dir;
                double wave = Time.time * 4.0 + i * 1.9;
                float radius = 0.034f + band * 0.01f + (float)Math.Sin(wave) * 0.005f;
                float lift = (float)Math.Cos(Time.time * 3.0 + i * 2.3) * 0.015f;
                float c = (float)Math.Cos(angle) * radius;
                float sn = (float)Math.Sin(angle) * radius;
                float size = (0.008f + (i % 4) * 0.0028f) * Cfg.Size;
                Transform t = state.dots[i].transform;
                t.position = new Vector3(
                    center.x + u.x * c + v.x * sn + axis.x * lift,
                    center.y + u.y * c + v.y * sn + axis.y * lift,
                    center.z + u.z * c + v.z * sn + axis.z * lift);
                t.localScale = new Vector3(size, size, size);
                Face(t);
                (state.dots[i].GetComponent(typeof(Renderer)) as Renderer).sharedMaterial = look;
            }
        }

        private static Color ColorFor(int m)
        {
            if (m == Strong) return new Color(0.118f, 0.612f, 1f, 1f);
            if (m == Weak) return new Color(0.196f, 1f, 0.392f, 1f);
            return new Color(1f, 0.157f, 0.157f, 1f);
        }

        private static ParticleSystem MakeSystem(string name, bool ring)
        {
            GameObject go = new GameObject(name);
            Object.DontDestroyOnLoad(go);
            ParticleSystem ps = go.AddComponent(typeof(ParticleSystem)) as ParticleSystem;
            ps.Stop();
            ParticleSystem.MainModule main = ps.main;
            main.loop = true;
            main.playOnAwake = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 400;
            main.startSpeed = new ParticleSystem.MinMaxCurve(0f);
            ParticleSystemRenderer renderer = go.GetComponent(typeof(ParticleSystemRenderer)) as ParticleSystemRenderer;
            renderer.material = mats[3];

            Gradient fade = new Gradient();
            fade.SetKeys(
                new GradientColorKey[] { new GradientColorKey(new Color(1f, 1f, 1f, 1f), 0f), new GradientColorKey(new Color(1f, 1f, 1f, 1f), 1f) },
                new GradientAlphaKey[] { new GradientAlphaKey(ring ? 0f : 1f, 0f), new GradientAlphaKey(1f, 0.2f), new GradientAlphaKey(1f, 0.65f), new GradientAlphaKey(0f, 1f) });
            ParticleSystem.ColorOverLifetimeModule fadeModule = ps.colorOverLifetime;
            fadeModule.enabled = true;
            fadeModule.color = new ParticleSystem.MinMaxGradient(fade);
            return ps;
        }

        // The wrist ring is a real particle system, so the orbs are born, drift and fade like the original
        private void ParticleRing(HandState state, Vector3 center, Vector3 axis)
        {
            if (state.ps == null)
            {
                state.ps = MakeSystem("SuperGlueRingFX", true);
                state.psObj = state.ps.gameObject;
                // Local space keeps every orb locked to the wrist while it moves
                ParticleSystem.MainModule space = state.ps.main;
                space.simulationSpace = ParticleSystemSimulationSpace.Local;
                ParticleSystem.ShapeModule shape = state.ps.shape;
                shape.enabled = true;
                shape.shapeType = ParticleSystemShapeType.Circle;
                shape.radius = Cfg.RingGap;
                shape.radiusThickness = 0f; // orbs spawn on the rim, so it reads as a ring
                shape.arc = 360f;
                // Noise pulls the orbs into loose clumps instead of an even ring
                ParticleSystem.NoiseModule noise = state.ps.noise;
                noise.enabled = true;
                noise.strength = new ParticleSystem.MinMaxCurve(0.004f);
                noise.frequency = 1.5f;
                ParticleSystem.VelocityOverLifetimeModule vel = state.ps.velocityOverLifetime;
                vel.enabled = true;
                vel.space = ParticleSystemSimulationSpace.Local;
                // Every velocity curve must use the same mode; z spreads the beads into a band along the wrist
                vel.x = new ParticleSystem.MinMaxCurve(0f, 0f);
                vel.y = new ParticleSystem.MinMaxCurve(0f, 0f);
                vel.z = new ParticleSystem.MinMaxCurve(-0.012f, 0.012f);
                vel.orbitalX = new ParticleSystem.MinMaxCurve(0f, 0f);
                vel.orbitalY = new ParticleSystem.MinMaxCurve(0f, 0f);
            }

            Transform t = state.psObj.transform;
            t.position = center;
            t.rotation = Quaternion.LookRotation(axis);

            ParticleSystem.ShapeModule ringShape = state.ps.shape;
            ringShape.radius = Cfg.RingGap;
            ParticleSystem.MainModule main = state.ps.main;
            main.startColor = new ParticleSystem.MinMaxGradient(ColorFor(mode));
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.5f, 1f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.005f * Cfg.Size, 0.010f * Cfg.Size);
            ParticleSystem.EmissionModule emission = state.ps.emission;
            emission.rateOverTime = new ParticleSystem.MinMaxCurve(Cfg.Orbs / 0.75f);
            ParticleSystem.VelocityOverLifetimeModule spin = state.ps.velocityOverLifetime;
            spin.orbitalZ = new ParticleSystem.MinMaxCurve(4.2f * Cfg.Speed * state.dir, 6.6f * Cfg.Speed * state.dir);
            if (!state.ps.isPlaying) state.ps.Play();
        }

        private ParticleSystem burstFx;
        private bool burstFailed;

        private void EmitBurst(Vector3 point)
        {
            if (burstFx == null)
            {
                burstFx = MakeSystem("SuperGlueBurstFX", false);
                ParticleSystem.EmissionModule emission = burstFx.emission;
                emission.enabled = false;
                ParticleSystem.ShapeModule shape = burstFx.shape;
                shape.enabled = true;
                shape.shapeType = ParticleSystemShapeType.Sphere;
                shape.radius = 0.015f;
                burstFx.Play();
            }
            burstFx.gameObject.transform.position = point;
            ParticleSystem.MainModule main = burstFx.main;
            main.startColor = new ParticleSystem.MinMaxGradient(ColorFor(mode));
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.5f, 0.8f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.12f, 0.4f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.006f * Cfg.Size, 0.012f * Cfg.Size);
            burstFx.Emit(Cfg.Burst);
        }

        private static void ShowRing(HandState state, bool visible)
        {
            if (!visible && state.ps != null && state.ps.isPlaying) state.ps.Stop();
            if (state.dots == null) return;
            foreach (GameObject dot in state.dots)
                if (dot != null) dot.SetActive(visible);
        }

        private static GameObject MakeQuad()
        {
            GameObject quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            Object.Destroy(quad.GetComponent(typeof(Collider)));
            Object.DontDestroyOnLoad(quad);
            return quad;
        }

        private static void Face(Transform t)
        {
            Camera cam = Camera.main;
            if (cam != null) t.rotation = cam.transform.rotation;
        }

        // Glossy sphere textures, one per mode, with the highlight baked in
        private static bool EnsureMaterials()
        {
            if (mats != null && mats[0] != null) return true;
            Shader shader = Shader.Find("Sprites/Default");
            if (shader == null) shader = Shader.Find("UI/Default");
            if (shader == null) return false;
            Color[] bases = { new Color(0.118f, 0.612f, 1f, 1f), new Color(0.196f, 1f, 0.392f, 1f), new Color(1f, 0.157f, 0.157f, 1f), new Color(1f, 1f, 1f, 1f) };
            mats = new Material[4];
            for (int k = 0; k < 4; k++)
            {
                Texture2D tex = new Texture2D(64, 64);
                for (int y = 0; y < 64; y++)
                    for (int x = 0; x < 64; x++)
                    {
                        float nx = (x - 31.5f) / 32f, ny = (y - 31.5f) / 32f;
                        float r2 = nx * nx + ny * ny;
                        if (r2 >= 1f) { tex.SetPixel(x, y, new Color(0f, 0f, 0f, 0f)); continue; }
                        float edge = (float)Math.Sqrt(r2);
                        // Measured from the showcase video: centered soft glow, about 0.9 bright in the middle
                        // fading to about 0.4 at the rim, no white highlight, softly feathered edge
                        float shade = 0.4f + 0.5f * (float)Math.Exp(-r2 / 0.18f);
                        float fall = Math.Max(0f, Math.Min(1f, (1f - edge) / 0.3f));
                        float alpha = fall * fall * (3f - 2f * fall);
                        tex.SetPixel(x, y, new Color(bases[k].r * shade, bases[k].g * shade, bases[k].b * shade, alpha));
                    }
                tex.Apply();
                Material m = new Material(shader);
                m.mainTexture = tex;
                mats[k] = m;
            }
            return true;
        }

        // Droplets that spray out of the glue point and fade
        private void Burst(Vector3 point)
        {
            if (!burstFailed && Cfg.Burst > 0 && EnsureMaterials())
            {
                try { EmitBurst(point); return; }
                catch (Exception e) { burstFailed = true; Debug.Log("[SuperGlue] burst " + e.Message); }
            }
            if (!EnsureMaterials()) return;
            for (int i = 0; i < Cfg.Burst; i++)
            {
                Vector3 dir = Normalize(new Vector3((float)rng.NextDouble() * 2f - 1f, (float)rng.NextDouble() * 2f - 1f, (float)rng.NextDouble() * 2f - 1f));
                float speed = 0.25f + (float)rng.NextDouble() * 0.45f;
                Puff puff = new Puff();
                puff.obj = MakeQuad();
                (puff.obj.GetComponent(typeof(Renderer)) as Renderer).sharedMaterial = mats[mode];
                puff.obj.transform.position = point;
                puff.vel = new Vector3(dir.x * speed, dir.y * speed, dir.z * speed);
                puff.size = 0.012f + (float)rng.NextDouble() * 0.014f;
                puff.born = Time.time;
                puffs.Add(puff);
            }
        }

        private void UpdatePuffs()
        {
            for (int i = puffs.Count - 1; i >= 0; i--)
            {
                Puff p = puffs[i];
                float age = (Time.time - p.born) / 0.8f;
                if (p.obj == null || age >= 1f)
                {
                    if (p.obj != null) Object.Destroy(p.obj);
                    puffs.RemoveAt(i);
                    continue;
                }
                Vector3 pos = p.obj.transform.position;
                float dt = Time.deltaTime;
                p.obj.transform.position = new Vector3(pos.x + p.vel.x * dt, pos.y + p.vel.y * dt, pos.z + p.vel.z * dt);
                p.vel = new Vector3(p.vel.x * 0.94f, p.vel.y * 0.94f, p.vel.z * 0.94f);
                float size = p.size * (1f - age);
                p.obj.transform.localScale = new Vector3(size, size, size);
                Face(p.obj.transform);
            }
        }

        private void OnDestroy()
        {
            RemoveAll();
            foreach (Puff p in puffs)
                if (p.obj != null) Object.Destroy(p.obj);
            foreach (HandState state in hands)
            {
                if (state.ring != null) Object.Destroy(state.ring);
                if (state.dots == null) continue;
                foreach (GameObject dot in state.dots)
                    if (dot != null) Object.Destroy(dot);
            }
        }

        private static Vector3 Cross(Vector3 a, Vector3 b)
        {
            return new Vector3(a.y * b.z - a.z * b.y, a.z * b.x - a.x * b.z, a.x * b.y - a.y * b.x);
        }

        private static Vector3 Normalize(Vector3 a)
        {
            float length = (float)Math.Sqrt(a.x * a.x + a.y * a.y + a.z * a.z);
            if (length < 0.0001f) return new Vector3(0f, 0f, 1f);
            return new Vector3(a.x / length, a.y / length, a.z / length);
        }

        private const BindingFlags All = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public
            | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;

        private static object Member(Type type, object target, string name)
        {
            for (Type t = type; t != null; t = t.BaseType)
            {
                FieldInfo field = t.GetField(name, All);
                if (field != null) return field.GetValue(target);
                PropertyInfo property = t.GetProperty(name, All);
                if (property != null) return property.GetValue(target, null);
            }
            return null;
        }

        public static object Read(object target, string name)
        {
            return target == null ? null : Member(target.GetType(), target, name);
        }

        private static object ReadStatic(Type type, string name)
        {
            return Member(type, null, name);
        }

        private static Type FindType(string fullName)
        {
            foreach (Assembly assembly in AppDomain.CurrentDomain.GetAssemblies())
            {
                Type type = assembly.GetType(fullName);
                if (type != null) return type;
            }
            return null;
        }
    }

    public class GlueContact : MonoBehaviour
    {
        public GlueManager manager;
        public Rigidbody body;
        public float armedUntil;

        private void OnCollisionStay(Collision collision)
        {
            Touch(collision);
        }

        private void OnCollisionEnter(Collision collision)
        {
            Touch(collision);
        }

        private void Touch(Collision collision)
        {
            if (manager == null || Time.time > armedUntil || collision.contactCount == 0) return;
            manager.Glue(body, collision.rigidbody, collision.GetContact(0).point);
        }
    }
}
