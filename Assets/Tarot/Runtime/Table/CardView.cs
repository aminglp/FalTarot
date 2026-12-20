using UnityEngine;
using UnityEngine.EventSystems;

namespace Tarot.Game
{
    public sealed class CardView : MonoBehaviour,
                                   IMotionSink,
                                   IPointerClickHandler,
                                   IPointerEnterHandler,
                                   IPointerExitHandler,
                                   IPointerMoveHandler
    {
        Transform body, shadow;
        MeshRenderer back, front, shade;
        MaterialPropertyBlock ink, face, blur;
        TableStyle style;
        MotionProfile motion;
        IMotionPlayer player;
        TableSpace space;
        Pose start, end, now;
        Vector2 direction;
        float hover, from, to, air;
        bool reversed, moved, glow;
        public int Index { get; private set; }
        public System.Action<int> Click;
        BoxCollider hit;
        public void Init(TableGeometry geo, TableStyle s, MotionProfile m, TableSpace coords,
                         IMotionPlayer animator)
        {
            style = s;
            motion = m;
            space = coords;
            player = animator;
            body = geo.Part(transform, geo.Edge, s.metal, "Edge").transform;
            back = geo.Part(body, geo.Ink, s.print, "Back");
            front = geo.Part(body, geo.Ink, s.print, "Front");
            front.transform.localRotation = Quaternion.Euler(0, 180, 0);
            back.transform.localPosition = Vector3.back * (s.thickness * .5f);
            front.transform.localPosition = -back.transform.localPosition;
            shade = geo.Part(transform, geo.Plane, s.shadow, "Contact shadow");
            shadow = shade.transform;
            // The input surface stays on the table while the visible card rises on hover.
            var surface = new GameObject("Card input");
            surface.transform.SetParent(transform, false);
            hit = surface.AddComponent<BoxCollider>();
            hit.size = new Vector3(s.aspect, 1, s.thickness);
            ink = new MaterialPropertyBlock();
            face = new MaterialPropertyBlock();
            blur = new MaterialPropertyBlock();
            ink.SetTexture("_MainTex", s.back);
            ink.SetFloat("_Foil", 1);
        }
        public void Display(int index, Pose origin, Pose target, Texture image, bool reverse, bool selected,
                            System.Action<int> action, float seconds, float delay, bool fresh)
        {
            player.Cancel(this);
            Index = index;
            Click = action;
            hit.enabled = action != null;
            if (hit.enabled)
            {
                space.Place(hit.transform, target.center, target.size, target.depth);
                hit.transform.rotation = Quaternion.Euler(target.pitch, target.yaw, -target.roll);
            }
            glow = selected;
            reversed = reverse;
            face.SetTexture("_MainTex", image != null ? image : style.back);
            front.SetPropertyBlock(face);
            hover = from = to = 0;
            direction = Vector2.zero;
            start = fresh ? origin : now;
            end = target;
            moved = (end.center - start.center).sqrMagnitude > .00001f ||
                    Mathf.Abs(start.flip - end.flip) > .1f || Mathf.Abs(end.size - start.size) > .001f;
            player.Play(this, Track.Pose, moved ? seconds : 0, delay);
        }
        public void Sample(Track track, float t, float arc)
        {
            if (track == Track.Hover)
                hover = Mathf.Lerp(from, to, t);
            else
            {
                now = Pose.Lerp(start, end, t);
                air = moved ? arc : 0;
            }
            Position();
        }
        void Position()
        {
            var p = now;
            float rise = air * motion.arc + hover * motion.lift;
            p.center.y -= rise * p.size;
            space.Place(body, p.center, p.size * (1 + hover * (motion.highlightScale - 1) + air * .08f),
                        p.depth + rise * .63f);
            var tilt = Quaternion.Euler(p.pitch - hover * (10 - direction.y * motion.tilt),
                                        p.yaw + direction.x * hover * motion.tilt, -p.roll);
            body.rotation = tilt * Quaternion.AngleAxis(p.flip, reversed ? Vector3.right : Vector3.up);
            var sh = now.center + Vector2.up * (glow ? 0 : p.size * (.038f + rise * .45f));
            space.Place(shadow, sh, p.size * 1.44f, -.19f + now.depth * .2f, style.aspect);
            shadow.rotation = Quaternion.Euler(p.pitch, 0, -p.roll);
            blur.SetFloat("_Lift", hover + air);
            blur.SetFloat("_Glow", glow ? 1 : 0);
            shade.SetPropertyBlock(blur);
            ink.SetFloat("_Glow", glow ? 1 : hover * .55f);
            ink.SetFloat("_Clock", motion.reduceMotion ? 0 : Time.unscaledTime);
            back.SetPropertyBlock(ink);
        }
        void Update()
        {
            if (!motion.reduceMotion && now.flip < 90)
            {
                ink.SetFloat("_Clock", Time.unscaledTime);
                back.SetPropertyBlock(ink);
            }
        }
        public void OnPointerClick(PointerEventData e)
        {
            if (e.button == PointerEventData.InputButton.Left) Click?.Invoke(Index);
        }
        public void OnPointerEnter(PointerEventData e)
        {
            if (!motion.reduceMotion) Aim(1);
        }
        public void OnPointerExit(PointerEventData e)
        {
            if (hover != 0 || to != 0) Aim(0);
        }
        public void OnPointerMove(PointerEventData e)
        {
            if (motion.reduceMotion) return;
            Vector3 point = hit.transform.InverseTransformPoint(e.pointerCurrentRaycast.worldPosition);
            direction = Vector2.ClampMagnitude(new Vector2(point.x / style.aspect, point.y) * 2, 1);
            Position();
        }
        void Aim(float v)
        {
            from = hover;
            to = v;
            player.Play(this, Track.Hover, motion.hover);
        }
        void OnDestroy()
        {
            player?.Cancel(this);
            Click = null;
        }
        public void Retire()
        {
            player.Cancel(this);
            Click = null;
            gameObject.SetActive(false);
            Destroy(gameObject);
        }
    }
}
