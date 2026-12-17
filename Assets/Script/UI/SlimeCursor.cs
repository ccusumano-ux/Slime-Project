using UnityEngine;
using UnityEngine.UI;

// Menu only. All children are visual, so EventSystem keeps the real mouse hit point.
public sealed class SlimeCursor : MonoBehaviour
{
    public RawImage jelly;
    public Image[] trail;
    [Range(24,64)] public float size = 38;
    [Range(.12f,.8f)] public float lifetime = .36f;
    [Range(4,32)] public float spacing = 15;

    // Sheet cells are idle, travelling upper-left, and pointing upper-left.
    static readonly Rect[] Frames = {
        new Rect(0,0,1f/3,1), new Rect(1f/3,0,1f/3,1), new Rect(2f/3,0,1f/3,1)
    };
    [Header("Flick response (screen pixels per second)")]
    [Min(0)] public float stretchStart = 650;
    [Min(1)] public float fullStretch = 1450;
    [Min(.01f)] public float stretchTime = .055f;
    [Min(.01f)] public float settleTime = .085f;
    SlimeCursorMorph morph;
    float amount, heading;
    bool right;
    Canvas canvas;
    float[] ages;
    Vector2 last, velocity;
    float remainder;
    int next;
    bool tracking, previousVisibility;

    void Awake()
    {
        canvas = GetComponentInParent<Canvas>();
        morph = jelly.gameObject.AddComponent<SlimeCursorMorph>();
        ages = new float[trail.Length];
        ResetTrail();
    }

    void ResetTrail()
    {
        amount = 0;
        remainder = 0;
        velocity = Vector2.zero;
        for (int i = 0; i < trail.Length; i++)
        {
            ages[i] = lifetime;
            trail[i].enabled = false;
        }
    }

    void LateUpdate()
    {
        Vector2 mouse = Input.mousePosition;
        if (!Application.isFocused || !Input.mousePresent || Input.touchCount > 0 ||
            !new Rect(0,0,Screen.width,Screen.height).Contains(mouse))
        {
            Release();
            return;
        }
        if (!tracking)
        {
            previousVisibility = Cursor.visible;
            Cursor.visible = false;
            tracking = true;
            jelly.enabled = true;
            last = mouse;
        }
        Draw(mouse, Time.unscaledDeltaTime, MenuPointer.Pointing, Input.GetMouseButton(0));
    }

    void Draw(Vector2 mouse, float dt, bool pointing, bool pressed)
    {
        float scale = Mathf.Max(.01f,canvas.scaleFactor);
        float width = size * Mathf.Clamp(scale,.9f,1.6f);
        Vector2 delta = mouse - last;
        float distance = delta.magnitude;
        float step = spacing * width / size;
        if (distance > step * trail.Length || dt > .15f)
        {
            ResetTrail();
            distance = 0;
            delta = Vector2.zero;
        }
        velocity = Vector2.Lerp(velocity, delta / Mathf.Max(.001f,dt), 1-Mathf.Exp(-26*dt));
        for (int i = 0; i < trail.Length; i++)
        {
            if (!trail[i].enabled) continue;
            ages[i] += dt;
            float left = Mathf.Clamp01(1 - ages[i] / lifetime);
            trail[i].enabled = left > 0;
            trail[i].rectTransform.localScale = Vector3.one * left;
            trail[i].canvasRenderer.SetAlpha(.87f * left);
        }
        // Stamp bubbles along the exact travelled segment. Their positions never drift.
        for (float d = step - remainder; d < distance; d += step)
        {
            int i = next++ % trail.Length;
            Image dot = trail[i];
            ages[i] = 0;
            dot.rectTransform.anchoredPosition = (last + delta * (d / distance)) / scale;
            dot.rectTransform.sizeDelta = Vector2.one * (width / scale * (.11f + .035f * (i%3)));
            dot.rectTransform.localScale = Vector3.one;
            dot.enabled = true;
            dot.canvasRenderer.SetAlpha(.87f);
        }
        remainder = (remainder + distance) % step;
        last = mouse;

        float speed = velocity.magnitude / Mathf.Clamp(scale,.9f,1.6f);
        float target = Mathf.SmoothStep(0,1,Mathf.InverseLerp(stretchStart, Mathf.Max(stretchStart+1,fullStretch), speed));
        if (pointing) amount = target = 0;
        if (target > 0)
        {
            float direction = Mathf.Atan2(velocity.y,velocity.x)*Mathf.Rad2Deg;
            if (amount < .025f)
            {
                heading = direction;
                right = velocity.x > 0;
            }
            // Retract before reversing, so a vertical flick never flips the face.
            else if (Mathf.Abs(Mathf.DeltaAngle(heading,direction)) > 105) target = 0;
            else heading = Mathf.LerpAngle(heading,direction,1-Mathf.Exp(-35*dt));
        }
        float response = target > amount ? stretchTime : settleTime;
        amount = Mathf.MoveTowards(amount,target,dt / response);
        float t = Mathf.SmoothStep(0,1,amount);
        bool moving = t > 0;
        bool mirror = moving && right;
        morph.SetShape(t,mirror);
        RectTransform body = jelly.rectTransform;
        jelly.uvRect = Frames[pointing ? 2 : t >= 1 ? 1 : 0];
        body.pivot = pointing ? new Vector2(.18f,.825f) :
            t >= 1 ? new Vector2(.25f,.63f) : moving ? new Vector2(.5f,.5f) : new Vector2(.49f,.5f);
        body.anchoredPosition = mouse / scale;
        body.sizeDelta = Vector2.one * (width / scale * 1.36f);
        float squash = pressed ? .88f : 1;
        float breath = pointing ? 1 : 1+.025f*Mathf.Sin(Time.unscaledTime*4)*(1-t);
        body.localScale = new Vector3((mirror?-1:1)*squash/breath, squash*breath, 1);
        float angle = Mathf.DeltaAngle(right ? 34 : 146,heading);
        // Undo the 12-degree face alignment as the mesh reaches the original travel cell.
        if (t < 1) angle += right ? 12 : -12;
        body.localRotation = Quaternion.Euler(0,0,angle*t);
    }

    void Release()
    {
        if (!tracking) return;
        Cursor.visible = previousVisibility;
        tracking = false;
        jelly.enabled = false;
        ResetTrail();
    }
    void OnApplicationFocus(bool focused) { if (!focused) Release(); }
    void OnDisable() => Release();
}
