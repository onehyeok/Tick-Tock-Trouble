using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 와인더 능력 "정지": R → 조준 화면. 일정 거리 안의 틱토이(플레이어·AI)에 조준점을 대면 그 모델이 파란색(덫 설치 가능 색) →
/// 좌클릭하면 무조건 발사 (빗나갈 수 있음). 맞으면 그 대상이 정지 (Lv1 2초 / Lv2 3.5초 / Lv3 5초). 우클릭·R 은 취소(능력 돌려받음).
/// </summary>
public static class WinderStop
{
    static readonly RaycastHit[] Hits = new RaycastHit[32];

    public static float Range => AbilitySettings.Current.stopRange;
    public static float Seconds(int level) => AbilitySettings.ByLevel(AbilitySettings.Current.stopSeconds, level);

    /// <summary>화면 가운데 조준점이 가리키는 정지 대상 (없으면 null). 벽에 가려지면 안 됨</summary>
    public static GameObject FindTarget(Camera cam, Transform self)
    {
        if (cam == null)
            return null;
        Ray ray = cam.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
        int n = Physics.RaycastNonAlloc(ray, Hits, Range + 3f, ~0, QueryTriggerInteraction.Ignore);
        float best = float.MaxValue;
        GameObject target = null;
        for (int i = 0; i < n; i++)
        {
            Collider c = Hits[i].collider;
            if (c == null || (self != null && c.transform.IsChildOf(self)) || Hits[i].distance >= best)
                continue;
            best = Hits[i].distance;
            target = TargetOf(c);
        }
        if (target == null)
            return null;
        // 거리는 와인더 몸 기준
        Vector3 from = self != null ? self.position : cam.transform.position;
        return Vector3.Distance(from, target.transform.position) <= Range ? target : null;
    }

    static GameObject TargetOf(Collider c)
    {
        TickToyAI ai = c.GetComponentInParent<TickToyAI>();
        if (ai != null)
            return ai.IsDead ? null : ai.gameObject;
        NetPuppet p = c.GetComponentInParent<NetPuppet>();
        if (p != null)
            return p.Alive && p.IsTickToyLike ? p.gameObject : null;
        return null;
    }

    /// <summary>좌클릭: 무조건 발사. 대상이 있으면 정지 (방장·오프라인 AI 는 바로, 다른 사람·다른 화면 AI 는 이벤트로). 발사 줄기는 모두의 화면에</summary>
    public static void Fire(Camera cam, Transform self, GameObject target, int level)
    {
        float seconds = Seconds(level);
        Vector3 from = cam != null ? cam.transform.position - cam.transform.up * 0.35f + cam.transform.right * 0.25f : self.position + Vector3.up * 1.5f;
        Vector3 to = AimPoint(cam, self, target);
        ShowShot(from, to);

        int id = 0;
        FusionMatchBackend online = FusionMatchBackend.Online;
        if (target != null)
        {
            TickToyAI ai = target.GetComponent<TickToyAI>();
            NetPuppet p = target.GetComponent<NetPuppet>();
            if (ai != null)
                ai.Stop(seconds); // AI 정지 상태는 네트워크 캐릭터 깃발로 모두에게 보임
            else if (p != null)
                id = p.NetId;
        }
        online?.SendStop(id, seconds, from, to);
    }

    /// <summary>발사 줄기 끝: 대상 몸 / 조준점이 닿은 곳 / 최대 거리</summary>
    static Vector3 AimPoint(Camera cam, Transform self, GameObject target)
    {
        if (target != null)
        {
            Renderer r = target.GetComponentInChildren<Renderer>();
            return r != null ? r.bounds.center : target.transform.position + Vector3.up;
        }
        if (cam == null)
            return self.position + self.forward * Range;
        Ray ray = cam.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
        int n = Physics.RaycastNonAlloc(ray, Hits, Range, ~0, QueryTriggerInteraction.Ignore);
        float best = Range;
        for (int i = 0; i < n; i++)
        {
            Collider c = Hits[i].collider;
            if (c != null && (self == null || !c.transform.IsChildOf(self)) && Hits[i].distance < best)
                best = Hits[i].distance;
        }
        return ray.GetPoint(best);
    }

    // ---------------- 발사 줄기 (파란 빛, 잠깐 보였다 사라짐) ----------------
    static Material shotMaterial;

    public static void ShowShot(Vector3 from, Vector3 to)
    {
        GameObject go = new GameObject("StopShot");
        LineRenderer lr = go.AddComponent<LineRenderer>();
        if (shotMaterial == null)
        {
            Shader sh = Shader.Find("Sprites/Default");
            if (sh != null)
                shotMaterial = new Material(sh);
        }
        lr.sharedMaterial = shotMaterial;
        lr.positionCount = 2;
        lr.SetPosition(0, from);
        lr.SetPosition(1, to);
        lr.widthMultiplier = 0.08f;
        lr.numCapVertices = 4;
        lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        lr.receiveShadows = false;
        go.AddComponent<StopShotFade>().line = lr;
    }

    // ---------------- 조준한 모델을 파란색으로 (덫 설치 가능 색) ----------------
    static readonly Color AimColor = new Color(0.15f, 0.7f, 1f, 1f);
    static Material aimMaterial;
    static GameObject highlighted;
    static Renderer[] highlightRenderers;
    static Material[][] highlightOriginal;

    public static void Highlight(GameObject target)
    {
        if (target == highlighted)
            return;
        ClearHighlight();
        if (target == null)
            return;
        if (aimMaterial == null)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Unlit");
            if (shader == null)
                shader = Shader.Find("Unlit/Color");
            if (shader == null)
                shader = Shader.Find("Sprites/Default");
            aimMaterial = new Material(shader);
            aimMaterial.name = "StopAimTarget";
            aimMaterial.color = AimColor;
            if (aimMaterial.HasProperty("_BaseColor"))
                aimMaterial.SetColor("_BaseColor", AimColor);
        }
        highlighted = target;
        var list = new System.Collections.Generic.List<Renderer>();
        foreach (Renderer r in target.GetComponentsInChildren<Renderer>(true))
        {
            if (r is ParticleSystemRenderer || r is SpriteRenderer || r is LineRenderer || r is TrailRenderer)
                continue;
            list.Add(r);
        }
        highlightRenderers = list.ToArray();
        highlightOriginal = new Material[highlightRenderers.Length][];
        for (int i = 0; i < highlightRenderers.Length; i++)
        {
            Renderer r = highlightRenderers[i];
            highlightOriginal[i] = r.sharedMaterials;
            Material[] blue = new Material[highlightOriginal[i].Length];
            for (int m = 0; m < blue.Length; m++)
                blue[m] = aimMaterial;
            r.sharedMaterials = blue;
        }
    }

    public static void ClearHighlight()
    {
        if (highlightRenderers != null)
        {
            for (int i = 0; i < highlightRenderers.Length; i++)
            {
                if (highlightRenderers[i] != null && highlightOriginal[i] != null)
                    highlightRenderers[i].sharedMaterials = highlightOriginal[i];
            }
        }
        highlighted = null;
        highlightRenderers = null;
        highlightOriginal = null;
    }
}

/// <summary>정지 발사 줄기: 0.25초 동안 가늘어지며 사라짐</summary>
public class StopShotFade : MonoBehaviour
{
    public LineRenderer line;
    float t;

    void Update()
    {
        t += Time.deltaTime;
        float k = Mathf.Clamp01(t / 0.25f);
        if (line != null)
        {
            Color c = new Color(0.3f, 0.75f, 1f, 1f - k);
            line.startColor = c;
            line.endColor = new Color(0.8f, 0.95f, 1f, 1f - k);
            line.widthMultiplier = 0.08f * (1f - k * 0.7f);
        }
        if (k >= 1f)
            Destroy(gameObject);
    }
}

/// <summary>정지 조준 화면: 가운데 원 (대상에 대면 파란색) + 안내 글</summary>
public class StopAimHud : MonoBehaviour
{
    static StopAimHud instance;
    static readonly Color Normal = new Color(1f, 1f, 1f, 0.85f);
    Image ring;
    Image dot;
    Text label;

    public static void Show(bool on)
    {
        if (!on)
        {
            if (instance != null)
                Destroy(instance.gameObject);
            instance = null;
            return;
        }
        if (instance == null)
        {
            GameObject go = new GameObject("StopAimHud", typeof(RectTransform), typeof(Canvas));
            instance = go.AddComponent<StopAimHud>();
            instance.Build();
        }
        instance.ring.color = Normal;
        instance.dot.color = Normal;
    }

    void Build()
    {
        Canvas canvas = GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 20;
        CanvasScaler scaler = gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        ring = MakeImage("Ring", RingSprite(128, 0.78f), 110f);
        dot = MakeImage("Dot", RingSprite(32, 0f), 14f);

        GameObject t = new GameObject("Label", typeof(RectTransform), typeof(Text));
        t.transform.SetParent(transform, false);
        label = t.GetComponent<Text>();
        label.font = UIKit.Font;
        label.fontSize = 30;
        label.alignment = TextAnchor.MiddleCenter;
        label.horizontalOverflow = HorizontalWrapMode.Overflow;
        label.raycastTarget = false;
        label.text = "좌클릭: 발사  (우클릭: 취소)";
        Outline o = t.AddComponent<Outline>();
        o.effectColor = new Color(0f, 0f, 0f, 0.8f);
        o.effectDistance = new Vector2(2f, -2f);
        RectTransform rt = label.rectTransform;
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = new Vector2(0f, -110f);
        rt.sizeDelta = new Vector2(1000f, 50f);
    }

    Image MakeImage(string name, Sprite sprite, float size)
    {
        GameObject go = new GameObject(name, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(transform, false);
        Image img = go.GetComponent<Image>();
        img.sprite = sprite;
        img.raycastTarget = false;
        RectTransform rt = img.rectTransform;
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(size, size);
        return img;
    }

    /// <summary>inner = 0 이면 꽉 찬 원, 아니면 고리</summary>
    static Sprite RingSprite(int size, float inner)
    {
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        Color32[] px = new Color32[size * size];
        float r = size * 0.5f - 1f;
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(size * 0.5f, size * 0.5f)) / r;
                float a = Mathf.Clamp01((1f - d) * r) * (inner > 0f ? Mathf.Clamp01((d - inner) * r) : 1f);
                px[y * size + x] = new Color32(255, 255, 255, (byte)(a * 255));
            }
        tex.SetPixels32(px);
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
    }

    void OnDestroy()
    {
        if (instance == this)
            instance = null;
    }
}
