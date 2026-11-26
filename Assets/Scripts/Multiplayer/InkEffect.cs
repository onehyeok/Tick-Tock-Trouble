using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 와인더 능력 "먹물 공격": 살아있는 틱토이 플레이어(AI 제외) 전원의 정면 시야를 먹물로 가림 (Lv1 3초 / Lv2 7초 / Lv3 10초).
/// 맞은 틱토이 얼굴(눈 쪽)에도 먹물이 묻어 모두의 화면에 보임. 근처 AI 로 변장(Q)하면 바로 사라짐.
/// 끝나갈 때 가장자리부터 자연스럽게 흐려지며 사라짐.
/// </summary>
public static class InkEffect
{
    /// <summary>와인더(나): 먹물 공격 사용 → 내 화면에 적용 + 다른 사람에게 알림</summary>
    public static void Use(int level)
    {
        float seconds = AbilitySettings.ByLevel(AbilitySettings.Current.inkSeconds, level);
        ApplyAll(seconds);
        FusionMatchBackend.Online?.SendInk(seconds);
    }

    /// <summary>지금 살아있는 틱토이 플레이어 전원에게 먹물 (내 틱토이면 화면도 가림)</summary>
    public static void ApplyAll(float seconds)
    {
        RoundManager rm = RoundManager.Instance;
        if (rm != null && !rm.LateSpectator && !rm.LocalIsWinderRole && rm.LocalAlive && rm.LocalPlayerObject != null)
        {
            InkFace.Attach(rm.LocalPlayerObject, seconds);
            InkOverlay.Show(seconds);
        }

        foreach (NetPuppet p in Object.FindObjectsByType<NetPuppet>(FindObjectsSortMode.None))
        {
            if (p != null && p.Alive && p.Kind == NetPose.KindTickToy)
                InkFace.Attach(p.gameObject, seconds);
        }
    }

    /// <summary>내 먹물이 묻어 있는지</summary>
    public static bool LocalInked => InkOverlay.Active;

    /// <summary>내 틱토이가 변장 → 내 화면·얼굴 먹물 지움 (다른 화면엔 SendInkClear 로)</summary>
    public static void ClearLocal()
    {
        InkOverlay.Hide();
        RoundManager rm = RoundManager.Instance;
        if (rm != null && rm.LocalPlayerObject != null)
            InkFace.Remove(rm.LocalPlayerObject);
    }

    /// <summary>id 플레이어의 얼굴 먹물 지움 (변장함)</summary>
    public static void Clear(int id)
    {
        FusionMatchBackend online = FusionMatchBackend.Online;
        if (online == null)
            return;
        if (id == online.LocalPlayerId)
        {
            ClearLocal();
            return;
        }
        GameObject go = online.CharacterObject(id);
        if (go != null)
            InkFace.Remove(go);
    }

    // ---------------- 먹물 그림 (Ink.png: 흰 바탕 검은 먹물 → 투명 바탕 먹물) ----------------
    static Texture2D inkTex;
    static Sprite inkSprite;
    static Color32[] inkPixels;
    public const int TexW = 512, TexH = 256;

    public static Color32[] InkPixels
    {
        get
        {
            if (inkPixels == null)
                Build();
            return inkPixels;
        }
    }

    public static Sprite InkSprite
    {
        get
        {
            if (inkSprite == null)
            {
                if (inkTex == null)
                    Build();
                if (inkTex != null)
                    inkSprite = Sprite.Create(inkTex, new Rect(0, 0, TexW, TexH), new Vector2(0.5f, 0.5f), TexW);
            }
            return inkSprite;
        }
    }

    static Texture SourceTexture()
    {
        TickToyHud hud = Object.FindAnyObjectByType<TickToyHud>(FindObjectsInactive.Include);
        if (hud != null && hud.InkTexture != null)
            return hud.InkTexture;
#if UNITY_EDITOR
        return UnityEditor.AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Images/Ability/Winder/Ink.png");
#else
        return null;
#endif
    }

    static void Build()
    {
        inkPixels = new Color32[TexW * TexH];
        Texture src = SourceTexture();
        if (src != null)
        {
            RenderTexture rt = RenderTexture.GetTemporary(TexW, TexH, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            RenderTexture prev = RenderTexture.active;
            Graphics.Blit(src, rt);
            RenderTexture.active = rt;
            Texture2D read = new Texture2D(TexW, TexH, TextureFormat.RGBA32, false);
            read.ReadPixels(new Rect(0, 0, TexW, TexH), 0, 0);
            read.Apply();
            RenderTexture.active = prev;
            RenderTexture.ReleaseTemporary(rt);
            Color32[] c = read.GetPixels32();
            Object.Destroy(read);
            for (int i = 0; i < c.Length; i++)
            {
                int lum = (c[i].r * 30 + c[i].g * 59 + c[i].b * 11) / 100;
                int a = Mathf.Clamp((235 - lum) * 255 / 200, 0, 255); // 어두울수록 진하게
                if (c[i].a < 255)
                    a = a * c[i].a / 255;
                inkPixels[i] = new Color32(8, 8, 12, (byte)a);
            }
        }
        else
        {
            // 그림이 없을 때: 둥근 먹물 덩어리
            for (int y = 0; y < TexH; y++)
                for (int x = 0; x < TexW; x++)
                {
                    float dx = (x - TexW * 0.5f) / (TexW * 0.42f), dy = (y - TexH * 0.5f) / (TexH * 0.42f);
                    float d = dx * dx + dy * dy;
                    inkPixels[y * TexW + x] = new Color32(8, 8, 12, (byte)(d < 1f ? 255 : 0));
                }
        }
        inkTex = new Texture2D(TexW, TexH, TextureFormat.RGBA32, false);
        inkTex.wrapMode = TextureWrapMode.Clamp;
        inkTex.SetPixels32(inkPixels);
        inkTex.Apply();
    }

    /// <summary>남은 시간 비율 → 사라지는 진행도 (0 = 진함, 1 = 다 사라짐). 끝나기 전 일정 구간에서만 진행</summary>
    public static float FadeProgress(float elapsed, float duration)
    {
        float fade = Mathf.Min(duration * 0.45f, 2.5f);
        float left = duration - elapsed;
        return fade <= 0f ? (left <= 0f ? 1f : 0f) : Mathf.Clamp01(1f - left / fade);
    }
}

/// <summary>내 화면 정면을 가리는 먹물 (가장자리부터 흐려지며 사라짐)</summary>
public class InkOverlay : MonoBehaviour
{
    static InkOverlay instance;
    public static bool Active => instance != null;

    RawImage image;
    Texture2D tex;
    Color32[] work;
    float[] dist;
    float duration;
    float elapsed;
    float lastFade = -1f;

    public static void Show(float seconds)
    {
        if (instance == null)
        {
            GameObject go = new GameObject("InkOverlay", typeof(RectTransform), typeof(Canvas));
            instance = go.AddComponent<InkOverlay>();
            instance.Build();
        }
        instance.duration = Mathf.Max(0.1f, seconds);
        instance.elapsed = 0f;
        instance.lastFade = -1f;
        instance.Paint(0f);
    }

    public static void Hide()
    {
        if (instance != null)
            Destroy(instance.gameObject);
        instance = null;
    }

    void Build()
    {
        Canvas canvas = GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = -5; // 게임 화면은 가리고, 체력·능력 UI 는 그 위에
        CanvasScaler scaler = gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        GameObject imgGo = new GameObject("Ink", typeof(RectTransform), typeof(RawImage));
        imgGo.transform.SetParent(transform, false);
        image = imgGo.GetComponent<RawImage>();
        image.raycastTarget = false;
        RectTransform rt = image.rectTransform;
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(2500f, 1250f); // 정면 시야를 거의 다 덮음

        int w = InkEffect.TexW, h = InkEffect.TexH;
        tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        image.texture = tex;
        work = new Color32[w * h];
        dist = new float[w * h];
        // 가운데에서 먼 정도 (+ 약간의 들쭉날쭉함 → 가장자리가 자연스럽게 번지며 사라짐)
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                float dx = (x - w * 0.5f) / (w * 0.5f), dy = (y - h * 0.5f) / (h * 0.5f);
                float n = Mathf.PerlinNoise(x * 0.035f, y * 0.035f) * 0.28f;
                dist[y * w + x] = Mathf.Sqrt(dx * dx + dy * dy) * 0.85f + n;
            }
    }

    /// <summary>k = 사라지는 진행도 (0 진함 → 1 사라짐). 가장자리부터 안쪽으로 투명해짐</summary>
    void Paint(float k)
    {
        if (Mathf.Abs(k - lastFade) < 0.004f)
            return;
        lastFade = k;
        Color32[] src = InkEffect.InkPixels;
        float r = Mathf.Lerp(1.6f, -0.3f, k);
        const float soft = 0.45f;
        for (int i = 0; i < work.Length; i++)
        {
            float m = Mathf.Clamp01((r - dist[i]) / soft);
            Color32 c = src[i];
            c.a = (byte)(c.a * m);
            work[i] = c;
        }
        tex.SetPixels32(work);
        tex.Apply();
    }

    void Update()
    {
        RoundManager rm = RoundManager.Instance;
        if (rm == null || !rm.LocalAlive)
        {
            Hide();
            return;
        }
        elapsed += Time.deltaTime;
        if (elapsed >= duration)
        {
            Hide();
            return;
        }
        // 맞는 순간 철퍽 (살짝 커졌다 제자리)
        float pop = Mathf.Clamp01(elapsed / 0.18f);
        image.rectTransform.localScale = Vector3.one * Mathf.Lerp(0.75f, 1f, 1f - (1f - pop) * (1f - pop));
        Paint(InkEffect.FadeProgress(elapsed, duration));
    }

    void OnDestroy()
    {
        if (instance == this)
            instance = null;
        if (tex != null)
            Destroy(tex);
    }
}

/// <summary>틱토이 얼굴(눈 쪽)에 묻은 먹물 — 모두의 화면에 보임</summary>
public class InkFace : MonoBehaviour
{
    SpriteRenderer sr;
    float duration;
    float elapsed;
    NetPuppet puppet;
    TickToyMove toy;

    public static void Attach(GameObject character, float seconds)
    {
        if (character == null)
            return;
        InkFace f = character.GetComponent<InkFace>();
        if (f == null)
            f = character.AddComponent<InkFace>();
        f.Begin(seconds);
    }

    public static void Remove(GameObject character)
    {
        if (character == null)
            return;
        InkFace f = character.GetComponent<InkFace>();
        if (f != null)
            Destroy(f);
    }

    void Begin(float seconds)
    {
        duration = Mathf.Max(0.1f, seconds);
        elapsed = 0f;
        puppet = GetComponent<NetPuppet>();
        toy = GetComponent<TickToyMove>();
        if (sr == null)
            Place();
    }

    void Place()
    {
        Renderer[] all = GetComponentsInChildren<Renderer>(false);
        Bounds body = new Bounds(transform.position, Vector3.zero);
        bool hasBody = false;
        Bounds face = default;
        bool hasFace = false;
        foreach (Renderer r in all)
        {
            if (r == null || !r.enabled || r is ParticleSystemRenderer || r is SpriteRenderer)
                continue;
            if (!hasBody) { body = r.bounds; hasBody = true; }
            else body.Encapsulate(r.bounds);
            if (r.name.Contains("Face_"))
            {
                if (!hasFace) { face = r.bounds; hasFace = true; }
                else face.Encapsulate(r.bounds);
            }
        }
        if (!hasBody)
            return;

        float height = Mathf.Max(0.3f, body.max.y - body.min.y);
        Vector3 fwd = transform.forward;
        fwd.y = 0f;
        if (fwd.sqrMagnitude < 0.001f)
            fwd = Vector3.forward;
        fwd.Normalize();
        Vector3 right = Vector3.Cross(Vector3.up, fwd);

        Vector3 center;
        float width;
        if (hasFace)
        {
            center = face.center + Vector3.up * height * 0.035f; // 표정 메쉬 가운데보다 살짝 위 = 눈
            center.y = Mathf.Clamp(center.y, body.min.y + height * 0.5f, body.min.y + height * 0.9f);
            width = 2f * (Mathf.Abs(right.x) * face.extents.x + Mathf.Abs(right.z) * face.extents.z) * 2.6f;
        }
        else
        {
            center = new Vector3(body.center.x, body.min.y + height * 0.7f, body.center.z);
            center += fwd * (Mathf.Abs(fwd.x) * body.extents.x + Mathf.Abs(fwd.z) * body.extents.z) * 0.8f;
            width = height * 0.4f;
        }
        width = Mathf.Clamp(width, height * 0.46f, height * 0.66f); // 두 눈을 완전히 덮고 얼굴 대부분을 가림

        GameObject go = new GameObject("InkFace");
        Transform parent = HeadBone();
        go.transform.SetParent(parent != null ? parent : transform, true);
        go.transform.position = center + fwd * (height * 0.07f);
        go.transform.rotation = Quaternion.LookRotation(-fwd, Vector3.up);
        go.transform.localScale = Vector3.one;
        Vector3 ls = go.transform.lossyScale;
        // 먹물 그림은 2:1 → 세로로 조금 늘려 눈 위·아래까지 덮음
        go.transform.localScale = new Vector3(width / Mathf.Max(0.0001f, ls.x), width * 1.35f / Mathf.Max(0.0001f, ls.y), 1f / Mathf.Max(0.0001f, ls.z));

        sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = InkEffect.InkSprite;
        Shader sh = Shader.Find("Sprites/Default");
        if (sh != null)
            sr.sharedMaterial = new Material(sh);
        sr.sortingOrder = 10;
    }

    Transform HeadBone()
    {
        Animator a = GetComponentInChildren<Animator>();
        if (a != null && a.isHuman)
        {
            Transform head = a.GetBoneTransform(HumanBodyBones.Head);
            if (head != null)
                return head;
        }
        foreach (Transform t in GetComponentsInChildren<Transform>())
        {
            if (t.name.EndsWith("Head") || t.name.EndsWith("head"))
                return t;
        }
        return null;
    }

    void Update()
    {
        bool dead = (puppet != null && !puppet.Alive) || (toy != null && toy.IsDead);
        elapsed += Time.deltaTime;
        if (sr == null || dead || elapsed >= duration)
        {
            Destroy(this);
            return;
        }
        float k = InkEffect.FadeProgress(elapsed, duration);
        float pop = Mathf.Clamp01(elapsed / 0.15f);
        sr.color = new Color(1f, 1f, 1f, (1f - k * k) * pop);
    }

    void OnDestroy()
    {
        if (sr != null)
        {
            if (sr.sharedMaterial != null)
                Destroy(sr.sharedMaterial);
            Destroy(sr.gameObject);
        }
    }
}
