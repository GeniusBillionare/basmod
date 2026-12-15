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
        public static ModOptionInt[] orbValues = { new ModOptionInt("10", 10), new ModOptionInt("20", 20), new ModOptionInt("30", 30), new ModOptionInt("40 (Default)", 40), new ModOptionInt("60", 60) };
        public static ModOptionFloat[] speedValues = { new ModOptionFloat("0.5x", 0.5f), new ModOptionFloat("1x", 1f), new ModOptionFloat("1.5x (Default)", 1.5f), new ModOptionFloat("2x", 2f), new ModOptionFloat("3x", 3f) };
        public static ModOptionFloat[] sizeValues = { new ModOptionFloat("0.5x", 0.5f), new ModOptionFloat("0.75x", 0.75f), new ModOptionFloat("1x (Default)", 1f), new ModOptionFloat("1.5x", 1.5f), new ModOptionFloat("2x", 2f) };
        public static ModOptionInt[] burstValues = { new ModOptionInt("Off", 0), new ModOptionInt("9", 9), new ModOptionInt("18 (Default)", 18), new ModOptionInt("30", 30) };
        public static ModOptionBool[] persistValues = { new ModOptionBool("Off", false), new ModOptionBool("On", true) };
        public static ModOptionBool[] flipValues = { new ModOptionBool("Normal", false), new ModOptionBool("Flipped", true) };

        [ModOption("Persistent Glue", "Keeps glue on items in the Home after level changes and restarts, as long as the game keeps the item there.", "persistValues", defaultValueIndex = 1)]
        public static bool persist = true;
        [ModOption("Wrist Orbs", "How many orbs circle your wrist.", "orbValues", defaultValueIndex = 3)]
        public static int orbs = 40;
        [ModOption("Orb Speed", "How fast the orbs spin.", "speedValues", defaultValueIndex = 2)]
        public static float speed = 1.5f;
        [ModOption("Orb Size", "Size of the orbs.", "sizeValues", defaultValueIndex = 2)]
        public static float size = 1f;
        [ModOption("Glue Burst", "Droplets that spray out when glue lands.", "burstValues", defaultValueIndex = 2)]
        public static int burst = 18;
        [ModOption("Spin Direction", "Flip which way the ring spins.", "flipValues")]
        public static bool flip = false;
    }

    public static class Cfg
    {
        public static bool Persist { get { try { return GlueSettings.persist; } catch { return true; } } }
        public static int Orbs { get { try { return Math.Max(0, Math.Min(60, GlueSettings.orbs)); } catch { return 40; } } }
        public static float Speed { get { try { return GlueSettings.speed; } catch { return 1.5f; } } }
        public static float Size { get { try { return GlueSettings.size; } catch { return 1f; } } }
        public static int Burst { get { try { return Math.Max(0, GlueSettings.burst); } catch { return 18; } } }
        public static bool Flip { get { try { return GlueSettings.flip; } catch { return false; } } }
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
                Clean();
                UpdatePuffs();
                if (!fileLoaded) LoadFile();
                Restore();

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

            if (pressed && !state.wasPressed)
            {
                state.startedEmpty = empty;
                state.pressedAt = Time.time;
            }

            // Quick tap with an empty hand changes the mode
            if (!pressed && state.wasPressed && state.startedEmpty && empty && Time.time - state.pressedAt < 0.3f)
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

            GlueContact contact = body.gameObject.GetComponent(typeof(GlueContact)) as GlueContact;
            if (contact == null) contact = body.gameObject.AddComponent(typeof(GlueContact)) as GlueContact;
            contact.manager = this;
            contact.body = body;
            contact.armedUntil = Time.time + 0.15f;
        }

        public void Glue(Rigidbody body, Rigidbody other, Vector3 point)
        {
            if (mode == Unglue || body == null || body == other) return;
            if (other != null && playerType != null && other.GetComponentInParent(playerType) != null) return;

            // Stop an NPC's limbs from gluing to their own body
            if (creatureType == null) creatureType = FindType("ThunderRoad.Creature");
            if (other != null && creatureType != null)
            {
                Component own = body.GetComponentInParent(creatureType);
                if (own != null && own == other.GetComponentInParent(creatureType)) return;
            }

            foreach (Bond bond in bonds)
                if ((bond.a == body && bond.b == other) || (bond.a == other && bond.b == body)) return;

            Bond made = new Bond();
            made.a = body;
            made.b = other;
            made.world = other == null;
            made.ball = mode == Weak;
            made.anchor = body.transform.InverseTransformPoint(point);
            made.connectedAnchor = other == null ? point : other.transform.InverseTransformPoint(point);
            made.id = ItemId(body);
            made.level = LevelId();
            made.worldPos = body.transform.position;
            made.worldRot = body.transform.rotation;
            if (other != null)
            {
                made.relPos = other.transform.InverseTransformPoint(body.transform.position);
                made.relRot = Quaternion.Inverse(other.transform.rotation) * body.transform.rotation;
            }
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
            bond.a.solverIterations = 8 + level * 12;
            bond.a.solverVelocityIterations = 2 + level * 3;
            if (bond.b != null)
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
                if (alive)
                {
                    if (bond.joint == null) Attach(bond);
                    Enforce(bond);
                    continue;
                }
                if (bond.joint != null) Object.Destroy(bond.joint);
                bonds.RemoveAt(i);
            }
        }

        // Stiff glue cannot separate: world glue is frozen in place and any drift is snapped back
        private void Enforce(Bond bond)
        {
            if (bond.ball) return;
            bool held = heldNow.Contains(bond.a) || (bond.b != null && heldNow.Contains(bond.b));
            if (held)
            {
                if (bond.world) bond.a.constraints = RigidbodyConstraints.None;
                return;
            }
            Vector3 pos;
            Quaternion rot;
            if (bond.world)
            {
                pos = bond.worldPos;
                rot = bond.worldRot;
                bond.a.constraints = RigidbodyConstraints.FreezeAll;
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
            if (bond.a != null && bond.world) bond.a.constraints = RigidbodyConstraints.None;
            if (!bond.world || bond.id == null) return;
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
            if (state.dots == null || state.dots[0] == null)
            {
                if (state.ring == null) { state.ring = new GameObject("SuperGlueRing"); Object.DontDestroyOnLoad(state.ring); }
                state.dots = new GameObject[DotMax];
                for (int i = 0; i < DotMax; i++) state.dots[i] = MakeQuad();
            }

            Material look = mats[mode];
            ShowRing(state, true);

            Vector3 center = hand.transform.position;
            Vector3 axis = hand.transform.forward;
            Component arm = Read(hand, "lowerArmPart") as Component;
            if (arm != null)
            {
                Vector3 from = arm.transform.position;
                axis = Normalize(new Vector3(center.x - from.x, center.y - from.y, center.z - from.z));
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
                float radius = 0.045f + band * 0.012f + (float)Math.Sin(wave) * 0.007f;
                float lift = (float)Math.Cos(Time.time * 3.0 + i * 2.3) * 0.012f;
                float c = (float)Math.Cos(angle) * radius;
                float sn = (float)Math.Sin(angle) * radius;
                float size = (0.011f + (i % 4) * 0.0035f) * Cfg.Size;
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

        private static void ShowRing(HandState state, bool visible)
        {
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
            Color[] bases = { new Color(0.1f, 0.4f, 1f, 1f), new Color(0.1f, 1f, 0.2f, 1f), new Color(1f, 0.1f, 0.1f, 1f) };
            mats = new Material[3];
            for (int k = 0; k < 3; k++)
            {
                Texture2D tex = new Texture2D(64, 64);
                for (int y = 0; y < 64; y++)
                    for (int x = 0; x < 64; x++)
                    {
                        float nx = (x - 31.5f) / 32f, ny = (y - 31.5f) / 32f;
                        float r2 = nx * nx + ny * ny;
                        if (r2 >= 1f) { tex.SetPixel(x, y, new Color(0f, 0f, 0f, 0f)); continue; }
                        float nz = (float)Math.Sqrt(1f - r2);
                        float light = Math.Max(0f, -0.35f * nx + 0.45f * ny + 0.82f * nz);
                        float spec = (float)Math.Pow(light, 24.0) * 0.9f;
                        float shade = 0.3f + 0.7f * light;
                        float alpha = Math.Min(1f, (1f - (float)Math.Sqrt(r2)) * 10f);
                        tex.SetPixel(x, y, new Color(
                            Math.Min(1f, bases[k].r * shade + spec),
                            Math.Min(1f, bases[k].g * shade + spec),
                            Math.Min(1f, bases[k].b * shade + spec), alpha));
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
