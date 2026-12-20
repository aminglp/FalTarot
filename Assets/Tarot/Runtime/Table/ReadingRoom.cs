using UnityEngine;
using Tarot.Core;
using UnityEngine.EventSystems;

namespace Tarot.Game
{
    public sealed class ReadingRoom : MonoBehaviour, IMotionSink, IPointerClickHandler
    {
        TableSpace space;
        TableStyle style;
        MotionProfile motion;
        IMotionPlayer animator;
        MeshRenderer background, crystal;
        Transform orb;
        Mesh foot;
        MaterialPropertyBlock paint, magic;
        float pulse, gesture;
        Phase current;
        public void Init(TableGeometry geometry, TarotSettings config, TableSpace coords,
                         IMotionPlayer player)
        {
            space = coords;
            style = config.style;
            motion = config.motion;
            animator = player;
            paint = new MaterialPropertyBlock();
            magic = new MaterialPropertyBlock();
            background = geometry.Part(transform, geometry.Plane, style.backdrop, "Illustration");
            orb = new GameObject("Crystal ball").transform;
            orb.SetParent(transform, false);
            crystal = Sphere("Nebula", style.orb, Vector3.zero, Vector3.one);
            foot = CrystalStand.Create(style.profile, style.segments);
            geometry.Part(orb, foot, style.metal, "Celestial brass stand");
        }
        MeshRenderer Sphere(string label, Material mat, Vector3 pos, Vector3 scale)
        {
            var sphere = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            sphere.name = label;
            sphere.transform.SetParent(orb, false);
            sphere.transform.localPosition = pos;
            sphere.transform.localScale = scale;
            var r = sphere.GetComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            return r;
        }
        public void Display(Phase phase, bool instant, int packets)
        {
            current = phase;
            bool home = phase == Phase.Home;
            bool cut = phase == Phase.Cut;
            space.Place(background.transform, new Vector2(.5f, .5f), 1, -.38f, space.Ratio);
            paint.SetTexture("_MainTex", space.Portrait ? style.salonTall : style.salon);
            paint.SetTexture("_Gesture", style.gesture);
            paint.SetTexture("_Hand", style.tableLeft);
            paint.SetTexture("_Table", space.Portrait ? style.tableTall : style.table);
            paint.SetFloat("_Mobile", space.Portrait ? 1 : 0);
            paint.SetFloat("_Ratio", space.Ratio);
            paint.SetFloat("_Cut", cut ? 1 : 0);
            paint.SetFloat("_Mix", home ? 0 : 1);
            paint.SetFloat("_FlameSway", motion.flameSway);
            paint.SetFloat("_Reach", style.pointerReach);
            orb.gameObject.SetActive(home);
            if (home) PlaceOrb();
            float delay = motion.brighten * .4f + (packets - 1) * motion.pileInterval + motion.gestureLead;
            animator.Play(this, Track.Gesture, cut && !instant ? motion.gestureEnter : 0, delay);
        }
        void PlaceOrb()
        {
            float radius = Mathf.Min(style.orbRadius, space.Ratio * .165f);
            space.Place(orb, new Vector2(.5f, space.Portrait ? style.orbPortraitY : style.orbY),
                        radius * 2 * (1 + pulse * .045f), -.09f);
        }
        public void Sample(Track track, float t, float arc)
        {
            if (track == Track.Pulse)
            {
                pulse = arc;
                PlaceOrb();
            }
            else gesture = t;
            Draw();
        }
        public void OnPointerClick(PointerEventData e) => Pulse();
        public void Pulse() => animator.Play(this, Track.Pulse, motion.pulse);
        void Update()
        {
            if (!motion.reduceMotion) Draw();
        }
        void OnDestroy()
        {
            animator?.Cancel(this);
            if (foot) Destroy(foot);
        }
        void Draw()
        {
            float t = motion.reduceMotion ? 0 : Time.unscaledTime;
            bool blinking = Mathf.Repeat(t + .32f * Mathf.Sin(t), motion.blinkInterval)
                > motion.blinkInterval - motion.blinkDuration;
            paint.SetTexture("_Reader", blinking ? style.blink : style.seer);
            float breath = Mathf.Sin(t * motion.breathSpeed);
            float bottom = space.Portrait ? style.seerBottom.y : style.seerBottom.x;
            float size = space.Portrait ? style.seerHeight.y : style.seerHeight.x;
            paint.SetVector("_Pose", new Vector4(bottom, size,
                breath * motion.breathHeight, Mathf.Deg2Rad * motion.sway * Mathf.Sin(t * motion.breathSpeed * .56f)));
            paint.SetFloat("_Invite", current == Phase.Cut ? gesture : 0);
            paint.SetFloat("_Sweep", Mathf.Sin(t * motion.gestureSpeed));
            paint.SetFloat("_FireTime", t * motion.flameSpeed);
            paint.SetFloat("_Clock", t);
            background.SetPropertyBlock(paint);
            magic.SetFloat("_Clock", t);
            magic.SetFloat("_Pulse", pulse);
            crystal.SetPropertyBlock(magic);
        }
    }
}
