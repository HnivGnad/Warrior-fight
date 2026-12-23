using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

[DefaultExecutionOrder(-100)]
public sealed partial class PlayerStatusPanel : MonoBehaviour
{
    private static readonly Color Gold = new Color32(255, 207, 114, 255);
    private static readonly Color Mint = new Color32(111, 231, 212, 255);
    private static readonly Color Dim = new Color32(164, 189, 208, 255);
    private static readonly Color Ink = new Color32(11, 22, 38, 255);
    private static readonly Color Slate = new Color32(28, 47, 67, 255);
    private static readonly Color Selected = new Color32(36, 78, 89, 255);
    private static readonly Color Paper = new Color32(244, 242, 226, 255);

    private readonly struct Lesson
    {
        public readonly string Name, Keys, Hint;
        public readonly int Book;
        public Lesson(string name, string keys, string hint, int book = -1)
        {
            Name = name; Keys = keys; Hint = hint; Book = book;
        }
    }

    private static readonly Lesson[] Lessons = {
        new("Di chuyển", "AD", "Giữ A sang trái, D sang phải."),
        new("Nhảy đôi", "KK", "Nhấn K lần hai khi đang trên không."),
        new("Lướt", "I", $"I lùi · A/D + I tiến · Né đòn khi lướt · {Player.DashCost} thể lực"),
        new("Chém", "J", "Tiến sát mục tiêu rồi chém."),
        new("Chém trên không", "KJ", "Nhảy rồi nhấn J để bổ xuống."),
        new("Phản đòn", "Q", "Nhấn Q khi đối thủ chuẩn bị đánh."),
        new("Liên hoàn kiếm", "JJJ", "Nhát thứ ba gây sát thương cao hơn."),
        new("Blood Slash", "U", $"Chém xa và hút máu  ·  {BloodSlash.ManaCost} mana", 0),
        new("Warden’s Grasp", "SU", $"Trói tối đa 4 mục tiêu  ·  {WardensGrasp.ManaCost} mana", 1),
        new("Kéo sang phải", "ADU", $"Undertow Anchor  ·  Kéo 1 địch  ·  {UndertowAnchor.ManaCost} mana", 2),
        new("Kéo sang trái", "DAU", $"Undertow Anchor  ·  Kéo 1 địch  ·  {UndertowAnchor.ManaCost} mana", 2),
        new("Nhật Thực", "WSU", "Tự bắn sau 1,5 s · A/D đổi hướng khi tụ"),
        new("Phượng Hoàng Hóa", "WU", $"Bật/tắt trên đất · {PhoenixMantle.Drain} mana/s · Hồi thêm 5 HP/s"),
        new("Thả xuống", "SK", "Giữ S, nhấn K trên bệ mỏng để rơi xuống.")
    };
    private static readonly string[] Bosses = { "Fallen Captain", "The Hollow Warden", "The Nautilus Regent" };
    private const int EclipseIndex = 11;
    private readonly Image[] locks = new Image[7];
    private Image lockedPreview;
    private Sprite smallSeal, largeSeal;
    private bool Locked(int index) => index == 12 ? !player.Phoenix.Unlocked
        : index == EclipseIndex ? !player.Solar.Unlocked
        : Lessons[index].Book >= 0 && !SkillBook.Learned(player, (BookSkill)Lessons[index].Book);
    private string EclipseProgress => $"{player.Solar.Form} · {player.Solar.Tier}/3 mảnh";

    private const int ComboStart = 6;
    private Player player;
    private Entity_Health health;
    private RectTransform overlay;
    private GuideDemo demo;
    private Image close, back;
    private RectTransform stage, detail;
    private Text detailHint;
    private bool viewing;
    private readonly Image[] tabs = new Image[3], rows = new Image[7];
    private readonly Text[] rowNames = new Text[7], tabNames = new Text[3], stats = new Text[7];
    private readonly Image[] icons = new Image[7], marks = new Image[7];
    private readonly Image[,] caps = new Image[7, 3];
    private readonly Text[,] letters = new Text[7, 3];
    private readonly Text[,] joins = new Text[7, 2];
    private Text hint, note;
    private Image book;
    private int page, choice;
    private float started, previousScale;
    public bool IsOpen { get; private set; }
    private const int DropIndex = 13;
    private int LessonAt(int row) => page == 1 ? ComboStart + row : row == 2 ? DropIndex : row > 2 ? row - 1 : row;
    private int Index => LessonAt(choice);
    private const int Pitch = 58;
    private int Count => page == EvolutionPage ? Titles.Length : page == 0 ? ComboStart + 1 : DropIndex - ComboStart;

    private void Start()
    {
        player = GetComponent<Player>();
        health = GetComponent<Entity_Health>();
    }

    private void Update()
    {
        if (GameMenu.Paused) return;
        if (health.IsDead) { Close(); return; }
        if (player.input.Player.Status.WasPressedThisFrame())
        {
            if (IsOpen) { Close(); return; }
            if (!overlay) Build();
            player.GetComponent<PlayerFeedback>().Resume();
            previousScale = Time.timeScale;
            Time.timeScale = 0;
            IsOpen = true;
            GameAudio.Play("Select");
            player.Skills.ResetSequence();
            overlay.gameObject.SetActive(true);
            RefreshStats();
            if (notice) Destroy(notice);
            if (focusNew) { page = EvolutionPage; choice = 0; focusNew = false; }
            Select(page, choice);
        }
        if (!IsOpen) return;
        AnimateEvolution();
        Navigate();
        if (!IsOpen || page == EvolutionPage || lockedPreview.gameObject.activeSelf) return;
        float t = (Time.unscaledTime - started) % (Index == EclipseIndex ? (player.Solar.Tier == 3 ? 5.75f : 4.25f) : GuideDemo.Period);
        int lit = demo.Draw(Index, t, player.Solar.Tier);
        for (int k = 0; k < Lessons[Index].Keys.Length; k++)
        {
            caps[choice, k].color = lit == k ? Gold : Slate;
            letters[choice, k].color = lit == k ? Ink : Paper;
        }
    }

    private void Close()
    {
        if (!IsOpen) return;
        FinishEvolution();
        confirming = false;
        if (viewing && detail && stage) SetDetail(false);
        IsOpen = false;
        GameAudio.Play("Back");
        if (overlay) overlay.gameObject.SetActive(false);
        if (Time.timeScale == 0) Time.timeScale = previousScale;
        player.Skills.ResetSequence();
        if (showSolar && isActiveAndEnabled)
        {
            showSolar = false;
            SolarUnlock.Show(player);
        }
    }

    private void SetDetail(bool show)
    {
        if (viewing == show || (show && Locked(Index))) return;
        viewing = show;
        detail.gameObject.SetActive(show);
        var parent = show ? detail : (RectTransform)detail.parent;
        stage.SetParent(parent, false);
        stage.anchoredPosition = show ? new Vector2(50, -26) : new Vector2(484, -93);
        stage.localScale = Vector3.one * (show ? 1.68f : 1f);
        var row = rows[choice].rectTransform;
        row.SetParent(parent, false);
        row.anchoredPosition = show ? new Vector2(50, -520) : new Vector2(24, -93 - choice * Pitch);
        if (show)
        {
            detailHint.text = Index == 12 ? "J × 3 · Đòn cuối bay 1 màn hình, trúng địch hoặc\ntường dày mới nổ · Vùng cháy kéo dài 3 giây" : Index != EclipseIndex ? LessonHint()
                : player.Solar.Tier == 3 ? "Toàn Thực – Thiên Phạt · A/D đổi hướng khi tụ\nTrúng đòn sẽ cháy 4 s · Đánh mục tiêu cháy +25%"
                : EclipseProgress + $" · {player.Solar.ManaCost}% mana · Tụ 1,5 s\nKhi tụ lực, nhấn A để quay trái hoặc D để quay phải";
            back.transform.SetAsLastSibling();
            started = Time.unscaledTime;
        }
        else detail.SetAsLastSibling();
    }

    private void Navigate()
    {
        var kb = Keyboard.current;
        var mouse = Mouse.current;
        bool click = mouse != null && mouse.leftButton.wasPressedThisFrame;
        Vector2 pos = click ? mouse.position.ReadValue() : Vector2.zero;
        if (kb != null && kb.escapeKey.wasPressedThisFrame)
        {
            if (confirming) { confirming = false; DrawEvolution(); }
            else if (viewing) SetDetail(false);
            else Close();
            return;
        }
        if (viewing)
        {
            if (click && RectTransformUtility.RectangleContainsScreenPoint(back.rectTransform, pos))
                SetDetail(false);
            else if (kb != null && kb.jKey.wasPressedThisFrame) started = Time.unscaledTime;
            return;
        }
        if (kb != null)
        {
            if (kb.aKey.wasPressedThisFrame || kb.dKey.wasPressedThisFrame ||
                kb.leftArrowKey.wasPressedThisFrame || kb.rightArrowKey.wasPressedThisFrame || kb.tabKey.wasPressedThisFrame)
                Select((page + (kb.aKey.wasPressedThisFrame || kb.leftArrowKey.wasPressedThisFrame ? 2 : 1)) % 3, 0);
            else if (kb.wKey.wasPressedThisFrame || kb.upArrowKey.wasPressedThisFrame)
                Select(page, (choice + Count - 1) % Count);
            else if (kb.sKey.wasPressedThisFrame || kb.downArrowKey.wasPressedThisFrame)
                Select(page, (choice + 1) % Count);
            if (kb.jKey.wasPressedThisFrame)
            {
                if (page == EvolutionPage) ChooseEvolution(); else SetDetail(true);
                return;
            }
        }
        if (!click) return;
        if (page == EvolutionPage)
        {
            if (RectTransformUtility.RectangleContainsScreenPoint(spend.rectTransform,pos)) { ChooseEvolution(); return; }
            for(int i=0;i<skillRows.Length;i++)
                if(RectTransformUtility.RectangleContainsScreenPoint(skillRows[i].rectTransform,pos)) { Select(page,i); return; }
        }
        else if (RectTransformUtility.RectangleContainsScreenPoint(stage, pos)) { SetDetail(true); return; }
        if (RectTransformUtility.RectangleContainsScreenPoint(close.rectTransform, pos)) { Close(); return; }
        for (int i = 0; i < tabs.Length; i++)
            if (RectTransformUtility.RectangleContainsScreenPoint(tabs[i].rectTransform, pos)) { Select(i, 0); return; }
        if (page == EvolutionPage) return;
        for (int i = 0; i < Count; i++)
            if (RectTransformUtility.RectangleContainsScreenPoint(rows[i].rectTransform, pos)) { Select(page, i); return; }
    }

    private void Select(int nextPage, int nextChoice)
    {
        if (page != nextPage || choice != nextChoice) GameAudio.Play("Tick",.36f);
        FinishEvolution();
        page = nextPage; choice = nextChoice;
        confirming = false;
        started = Time.unscaledTime;
        for (int i = 0; i < tabs.Length; i++)
        {
            tabs[i].color = page == i ? Gold : Slate;
            tabNames[i].color = page == i ? Ink : Paper;
        }
        evolutionBoard.gameObject.SetActive(page == EvolutionPage);
        if (page == EvolutionPage)
        {
            foreach (var row in rows) row.gameObject.SetActive(false);
            stage.gameObject.SetActive(false);
            lockedPreview.gameObject.SetActive(false);
            DrawEvolution();
            return;
        }
        for (int i = 0; i < rows.Length; i++)
        {
            rows[i].gameObject.SetActive(i < Count);
            if (i >= Count) continue;
            int index = LessonAt(i);
            var rect = rows[i].rectTransform;
            rect.anchoredPosition = new Vector2(24, -93 - i * Pitch);
            rect.sizeDelta = new Vector2(439, Pitch - 6);
            marks[i].rectTransform.sizeDelta = new Vector2(4, Pitch - 6);
            rowNames[i].rectTransform.sizeDelta = new Vector2(196, Pitch - 6);
            Lesson item = Lessons[index];
            bool selected = choice == i;
            marks[i].enabled = selected;
            rows[i].color = selected ? Selected : Slate;
            bool locked = Locked(index);
            locks[i].rectTransform.sizeDelta = new Vector2(435, Pitch - 6);
            locks[i].gameObject.SetActive(locked);
            icons[i].gameObject.SetActive(!locked);
            if (locked)
            {
                rowNames[i].text = "";
                icons[i].sprite = null;
                for (int k = 0; k < 3; k++) caps[i,k].gameObject.SetActive(false);
                for (int j = 0; j < 2; j++) joins[i,j].text = "";
                continue;
            }
            rowNames[i].text = index == EclipseIndex && player.Solar.Tier == 3 ? "Thiên Phạt" : item.Name;
            rowNames[i].color = selected ? Gold : Paper;
            icons[i].sprite = demo.Icon(index);
            icons[i].preserveAspect = true;
            icons[i].rectTransform.sizeDelta = new Vector2(page == 0 || index == 6 ? 76 : 43, 46);
            icons[i].rectTransform.anchoredPosition = new Vector2(page == 0 || index == 6 ? -2 : 14, page == 0 ? -3 : -8);
            for (int k = 0; k < 3; k++)
            {
                int j = item.Keys.Length - 1 - k;
                caps[i,k].gameObject.SetActive(j >= 0);
                if (j < 0) continue;
                caps[i,k].rectTransform.anchoredPosition = new Vector2(389 - 59 * j, -8);
                caps[i,k].color = selected ? Slate : Ink;
                letters[i,k].color = Paper;
                letters[i,k].text = item.Keys[k].ToString();
            }
            for (int j = 0; j < 2; j++)
            {
                joins[i,j].rectTransform.sizeDelta = new Vector2(23, Pitch - 6);
                joins[i,j].text = j + 1 < item.Keys.Length ? (index == 0 ? "/" : index == DropIndex ? "+" : "→") : "";
            }
        }
        bool hidden = Locked(Index);
        stage.gameObject.SetActive(!hidden);
        lockedPreview.gameObject.SetActive(hidden);
        if (hidden)
        {
            hint.rectTransform.anchoredPosition = new Vector2(484, -401);
            hint.text = "Khóa · Học bằng 1 mảnh ở mục Tiến hóa";
            note.text = "";
            book.gameObject.SetActive(false);
            return;
        }
        var lesson = Lessons[Index];
        hint.text = LessonHint();
        hint.rectTransform.anchoredPosition = new Vector2(484, lesson.Book < 0 ? -407 : -383);
        book.gameObject.SetActive(lesson.Book >= 0);
        if (Index == 12)
        {
            hint.rectTransform.anchoredPosition = new Vector2(484, -380);
            note.color = Gold;
            note.text = (player.Evolution.Rank(EvolutionSkill.Phoenix) > 0 ? CurrentForm() : "Tăng chỉ số · Nhảy đôi cao đều") +
                "\nJ × 3 phóng lửa · Cạn mana tự tắt";
            return;
        }
        if (Index == EclipseIndex)
        {
            hint.rectTransform.anchoredPosition = new Vector2(484, -380);
            if (player.Solar.Tier == 3)
            {
                hint.text = "Hồi 20% HP · Giảm 50% sát thương khi tụ";
                note.text = $"{player.Solar.ManaCost}% mana · 80–140 sát thương · Tụ 1,5 s\nThời gian dừng · Nhấn J đánh địch cháy +25%";
                note.color = Gold;
                return;
            }
            hint.text = EclipseProgress + " · Giảm 50% ST · Hồi 20% HP";
            note.text = $"{player.Solar.ManaCost}% mana · {SolarEclipse.Damage(0, player.Solar.Tier):0.#}–{SolarEclipse.Damage(1, player.Solar.Tier):0.#} sát thương\n"
                + "Dùng 3 mảnh cho Nhật Thực để đạt Thiên Phạt";
            note.color = Mint;
            return;
        }
        if (lesson.Book >= 0)
        {
            var skill = (BookSkill)lesson.Book;

            book.sprite = Resources.Load<Sprite>("Tome" + skill);
            note.color = Mint;
            note.text = CurrentForm() is { Length: > 0 } form ? form : "Đã học   ·   " + Bosses[lesson.Book];
        }
        else
        {
            note.text = "";
            note.color = Dim;
        }
    }

    private void RefreshStats()
    {
        var attributes = GetComponent<Entity_Stats>();
        stats[0].text = $"{health.CurrentHealth:0.#} / {attributes.GetMaxHealth():0.#}";
        stats[1].text = player.Empowered ? $"+{player.RegenPerSecond:0.#} HP/s"
            : $"+{player.RegenPerSecond:0.#}/s sau {Player.FirstHealSeconds}s";
        stats[2].text = (GetComponent<Player_Combat>().damage * player.Power).ToString("0.#");
        stats[3].text = $"{attributes.GetEvasion():0.#}%";
        stats[4].text = player.MovementSpeed.ToString("0.#");
        int manaRate = player.Empowered ? -(int)PhoenixMantle.Drain : Player.ManaPerSecond;
        stats[5].text = $"{Mathf.FloorToInt(player.Mana)} ({manaRate:+0;-0;0}/s)";
        stats[6].text = $"{Mathf.FloorToInt(player.Stamina)} (+{player.StaminaRate}/s)";
    }

    private void Build()
    {
        var art = Resources.Load<GuideArt>("GuideArt");
        overlay = new GameObject("Player guide", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler)).GetComponent<RectTransform>();
        overlay.gameObject.SetActive(false);
        var canvas = overlay.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;
        var scaler = overlay.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1280, 720);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
        var shade = Box(overlay, 0, 0, 0, 0, new Color32(4, 10, 21, 176)).rectTransform;
        shade.anchorMin = Vector2.zero;
        shade.anchorMax = Vector2.one;
        var frame = Box(overlay, 0, 0, 1112, 602, new Color32(186, 132, 66, 255)).rectTransform;
        frame.anchorMin = frame.anchorMax = frame.pivot = new Vector2(.5f, .5f);
        frame.anchoredPosition = Vector2.zero;
        var panel = Box(frame, 2, 2, 1108, 598, Ink).rectTransform;
        Box(panel, 0, 0, 1108, 73, new Color32(17, 33, 52, 255));
        Box(panel, 22, 9, 55, 55, Color.white).sprite = Resources.Load<Sprite>("CounterSword");
        Label(panel, "SỔ TAY", 87, 12, 174, 48, 28, Gold, true);
        for (int i = 0; i < tabs.Length; i++)
        {
            tabs[i] = Box(panel, 224 + 154 * i, 15, 148, 43, Slate);
            tabNames[i] = Label(tabs[i].transform, i == 0 ? "Điều khiển" : i == 1 ? "Combo" : "Tiến hóa", 0, 0, 148, 43, 21, Paper, true, true);
        }
        Label(panel, "A/D Trang   W/S Duyệt   J Chọn", 696, 15, 267, 43, 17, Dim);
        close = Box(panel, 965, 15, 119, 43, Slate);
        Label(close.transform, "Esc  Đóng", 0, 0, 119, 43, 19, Paper, true, true);
        smallSeal = GuideLock.Create(false);
        largeSeal = GuideLock.Create(true);
        for (int i = 0; i < rows.Length; i++)
        {
            rows[i] = Box(panel, 24, 93 + i * 67, 439, 61, Slate);
            var row = rows[i].transform;
            locks[i] = Box(row, 4, 0, 435, 61, Color.white);
            locks[i].sprite = smallSeal;
            marks[i] = Box(row, 0, 0, 4, 61, Gold);
            icons[i] = Box(row, 0, 0, 48, 48, Color.white);
            rowNames[i] = Label(row, "", 72, 0, 196, 61, 20, Paper, true);
            for (int k = 0; k < 3; k++)
            {
                caps[i,k] = Box(row, 0, 13, 36, 35, Ink);
                letters[i,k] = Label(caps[i,k].transform, "", 0, 0, 36, 35, 21, Paper, true, true);
            }
            for (int j = 0; j < 2; j++)
                joins[i,j] = Label(row, "", 366 - j * 59, 0, 23, 61, 19, Mint, true, true);
        }
        stage = Box(panel, 484, 93, 600, 284, Slate).rectTransform;
        stage.gameObject.AddComponent<RectMask2D>();
        demo = new GuideDemo(stage, art);
        lockedPreview = Box(panel, 484, 93, 600, 284, Color.white);
        lockedPreview.sprite = largeSeal;
        hint = Label(panel, "", 484, 383, 600, 46, 23, Paper, true, true);
        book = Box(panel, 497, 437, 32, 34, Color.white);
        note = Label(panel, "", 532, 431, 504, 46, 18, Dim, false, true);
        BuildEvolution(panel);
        Box(panel, 24, 505, 1060, 1, Selected);
        detail = Box(panel, 0, 0, 1108, 598, Ink).rectTransform;
        back = Box(detail, 885, 42, 156, 42, Ink);
        Label(back.transform, "Esc  Quay lại", 0, 0, 156, 42, 19, Gold, true, true);
        detailHint = Label(detail, "", 507, 520, 555, 61, 21, Paper, true, true);
        detail.gameObject.SetActive(false);
        string[] titles = { "Sinh lực", "Hồi máu", "Sát thương", "Né tránh", "Tốc độ", "Mana", "Thể lực" };
        for (int i = 0; i < titles.Length; i++)
        {
            int x = 26 + 151 * i;
            if (i > 0) Box(panel, x, 526, 1, 49, Slate);
            Label(panel, titles[i], x, 516, 151, 26, 17, Dim, false, true);
            stats[i] = Label(panel, "", x, 543, 151, 37, 22, Mint, true, true);
        }
        detail.SetAsLastSibling();
    }

    internal static Image Box(Transform parent, float x, float y, float w, float h, Color color)
    {
        var image = new GameObject("Panel", typeof(Image)).GetComponent<Image>();
        image.color = color;
        image.raycastTarget = false;
        Place(image.rectTransform, parent, x, y, w, h);
        return image;
    }

    internal static Text Label(Transform parent, string text, float x, float y, float w, float h,
        int size, Color color, bool bold = false, bool centered = false)
    {
        var label = new GameObject("Label", typeof(Text)).GetComponent<Text>();
        Place(label.rectTransform, parent, x, y, w, h);
#if UNITY_WEBGL
        label.font = Resources.Load<Font>("BeVietnamPro-Bold");
#else
        label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
#endif
        label.fontSize = size;
#if !UNITY_WEBGL
        label.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
#endif
        label.alignment = centered ? TextAnchor.MiddleCenter : TextAnchor.MiddleLeft;
        label.color = color;
        label.raycastTarget = false;
        label.text = text;
        return label;
    }

    private static void Place(RectTransform rect, Transform parent, float x, float y, float w, float h)
    {
        rect.SetParent(parent, false);
        rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.up;
        rect.sizeDelta = new Vector2(w, h);
        rect.anchoredPosition = new Vector2(x, -y);
    }

    private void OnDisable() => Close();
    private void OnDestroy() { GuideLock.Release(smallSeal); GuideLock.Release(largeSeal); demo?.Dispose(); if (overlay) Destroy(overlay.gameObject); }
}
