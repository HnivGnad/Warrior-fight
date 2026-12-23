using UnityEngine;
using UnityEngine.UI;

public sealed partial class PlayerStatusPanel
{
    private const int EvolutionPage = 2;
    private static readonly string[] Titles = { "Nhật Thực", "Blood Slash", "Warden’s Grasp", "Undertow Anchor", "Phượng Hoàng Hóa" };
    private static readonly int[] SkillIcons = { 11, 7, 8, 9, 12 };
    private static readonly string[] Sources = { "Học trực tiếp bằng 1 mảnh", "Fallen Captain", "The Hollow Warden", "The Nautilus Regent", "The Last Toll" };
    private static readonly string[,] Forms = {
        { "Khuyết Nhật", "Song Nhật", "Toàn Thực · Thiên Phạt" },
        { "Huyết Nha", "Song Trảm", "Huyết Nguyệt" },
        { "Gai Ngọc", "Rừng Gai", "Địa Mộc" },
        { "Neo Lam", "Triều Dâng", "Tâm Bão" },
        { "Lông Lửa", "Hỏa Vũ", "Hỏa Phượng Trùng Sinh" }
    };
    private static readonly string[,] Effects = {
        { "Tụ lực rồi bắn\nmột quả cầu", "Gây sát thương\ngấp đôi cấp 1", "Dừng thời gian, giáng\ntia lửa thiêu đốt địch" },
        { "Chém 1 địch, hút máu\nbằng 13% sát thương", "Chém bồi cùng mục tiêu\nthêm 20% sát thương", "Xuyên tối đa 3 địch\nNổ chữ X ở địch đầu" },
        { "Gai trói quái thường\ntrong 3 giây", "Gai mọc cả phía trước\nvà sau lưng", "Rễ trói bung gai,\nđánh thêm một lần" },
        { "Kéo 1 địch về gần\nTầm kéo 14", "Sóng đôi kéo tối đa\n2 địch về gần", "Kéo tối đa 3 địch\nTạo xoáy khi thu neo" },
        { "Khi cường hóa, hồi\nthêm 7 HP mỗi giây", "Bán kính vùng cháy\ntăng 25%", "Phượng hoàng nổ lại\nkhi vùng lửa tắt" }
    };

    private readonly RawImage[] previews = new RawImage[3];
    private readonly Image[] borders = new Image[3];
    private readonly Text[] tiers = new Text[3], rowLevels = new Text[5];
    private RectTransform evolutionBoard;
    private readonly Image[] skillRows = new Image[5], emblems = new Image[5];
    private readonly Text[] skills = new Text[5], forms = new Text[3], effects = new Text[3];
    private readonly Image[,] gems = new Image[5,3];
    private Text balance, confirm, source, skillName;
    private Image spend;
    private bool confirming, focusNew, showSolar;
    private GameObject notice;

    private Image flyingShard;
    private readonly Image[] sparks = new Image[12];
    private float evolutionTime = -1;

    internal static Color SkillColor(EvolutionSkill skill) => skill switch
    {
        EvolutionSkill.Blood => new Color32(255, 112, 121, 255),
        EvolutionSkill.Grasp => new Color32(127, 243, 161, 255),
        EvolutionSkill.Anchor => new Color32(100, 211, 255, 255),
        EvolutionSkill.Phoenix => new Color32(255, 158, 66, 255),
        _ => Gold
    };

    private void BuildShardAnimation()
    {
        for (int i = 0; i < sparks.Length; i++)
        {
            var spark = sparks[i] = Box(evolutionBoard, 0, 0, 6, 6, Gold);
            spark.rectTransform.pivot = Vector2.one * .5f;
            spark.enabled = false;
        }
        flyingShard = Box(evolutionBoard, 0, 0, 36, 44, Color.white);
        flyingShard.rectTransform.pivot = Vector2.one * .5f;
        flyingShard.sprite = player.Solar.Art.Shard();
        flyingShard.preserveAspect = true;
        flyingShard.enabled = false;
    }

    private void FinishEvolution()
    {
        if (evolutionTime < 0) return;
        evolutionTime = -1;
        flyingShard.enabled = false;
        foreach (var spark in sparks) spark.enabled = false;
        DrawEvolution();
    }

    private void AnimateEvolution()
    {
        if (evolutionTime < 0) return;
        float age = Time.unscaledTime - evolutionTime;
        if (age >= 1.55f) { FinishEvolution(); return; }
        var skill = (EvolutionSkill)choice;
        int rank = player.Evolution.Rank(skill);
        var tint = SkillColor(skill);
        var socket = gems[choice,rank-1];
        var end = (Vector2)evolutionBoard.InverseTransformPoint(socket.rectTransform.TransformPoint(socket.rectTransform.rect.center));
        var origin = new Vector2(946,-28);
        float flight = Mathf.Clamp01(age/.48f);
        float burst = Mathf.Clamp01((age-.48f)/.48f);
        socket.color = flight < 1 ? Ink : Color.Lerp(Color.white, tint, burst);
        flyingShard.enabled = flight < 1;
        flyingShard.rectTransform.anchoredPosition = Vector2.Lerp(origin,end,Mathf.SmoothStep(0,1,flight))
            + Vector2.down * (Mathf.Sin(Mathf.PI * flight) * 58);
        flyingShard.rectTransform.localScale = Vector3.one * (1.2f-.78f*flight);
        forms[rank-1].color = tint;
        spend.color = Color.Lerp(Selected, Ink, .28f);
        confirm.color = tint;
        confirm.text = "ĐÃ TIẾN HÓA   ·   " + Forms[choice,rank-1] + "   " + rank + "/3";
        for (int i=0; i<sparks.Length; i++)
        {
            var spark = sparks[i];
            float angle = i * Mathf.PI / 6;
            var ray = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
            if (flight < 1)
            {
                float t = flight - .014f * (i+1);
                spark.enabled = t > 0;
                spark.rectTransform.anchoredPosition = Vector2.Lerp(origin,end,Mathf.SmoothStep(0,1,t))
                    + Vector2.down * (Mathf.Sin(Mathf.PI*t)*58) + ray*4;
            }
            else
            {
                spark.enabled = burst<1;
                spark.rectTransform.anchoredPosition = end + ray * (10+(1-(1-burst)*(1-burst))*(i%2==0?34:19));
            }
            spark.color = i%3==0 ? Paper : tint;
            spark.rectTransform.localScale = Vector3.one * (1-burst) * (i%2==0?1:.6f);
        }
    }

    private string CurrentForm()
    {
        if (Index < 7 || Index > 12) return "";
        var skill = Index switch
        {
            7 => EvolutionSkill.Blood, 8 => EvolutionSkill.Grasp,
            9 or 10 => EvolutionSkill.Anchor, 11 => EvolutionSkill.Eclipse,
            _ => EvolutionSkill.Phoenix
        };
        int rank = player.Evolution.Rank(skill);
        return rank == 0 ? "" : Forms[(int)skill, rank-1] + "  ·  " + rank + "/3";
    }

    private string LessonHint()
    {
        if (Index is 9 or 10)
            return $"Undertow Anchor  ·  Kéo tối đa {UndertowAnchor.TargetLimit(player.Evolution.Rank(EvolutionSkill.Anchor))} địch  ·  {UndertowAnchor.ManaCost} mana";
        if (Index == 12 && player.Evolution.Rank(EvolutionSkill.Phoenix) >= 1)
            return $"Bật/tắt trên đất · {PhoenixMantle.Drain} mana/s · Hồi thêm 7 HP/s";
        return Lessons[Index].Hint;
    }

    internal void ShardFound()
    {
        focusNew = true;
        ShowReward(player.Solar.Art.Shard(), "+1 MẢNH TIẾN HÓA", "O   Mở sổ tay để phân bổ");
    }

    internal void BookUpgrade(EvolutionSkill skill, Sprite bookIcon, bool upgraded)
    {
        int rank = player.Evolution.Rank(skill);
        ShowReward(bookIcon, Titles[(int)skill], upgraded
            ? Forms[(int)skill,rank-1] + "  ·  " + rank + "/3"
            : "Đã đạt cấp tối đa  ·  3/3");
    }

    private void ShowReward(Sprite icon, string heading, string detail)
    {
        if (notice) Destroy(notice);
        var canvas = new GameObject("Evolution notice", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler));
        notice = canvas;
        canvas.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.GetComponent<Canvas>().sortingOrder = 76;
        var scaler = canvas.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1280,720);
        var badge = Box(canvas.transform,0,0,408,64,Gold).rectTransform;
        badge.anchorMin = badge.anchorMax = badge.pivot = new Vector2(.5f,1);
        badge.anchoredPosition = Vector2.down * 80;
        Box(badge,3,3,402,58,Ink);
        Box(badge,16,12,40,40,Color.white).sprite = icon;
        Label(badge,heading,67,4,320,30,22,Gold,true);
        Label(badge,detail,67,31,320,26,18,Paper);
        Destroy(canvas,3f);
    }

    private void BuildEvolution(Transform panel)
    {
        evolutionBoard = Box(panel,0,78,1108,425,Ink).rectTransform;
        for (int i=0;i<Titles.Length;i++)
        {
            var row = skillRows[i] = Box(evolutionBoard,22,12+81*i,324,74,Slate);
            emblems[i] = Box(row.transform,12,10,54,54,Color.white);
            emblems[i].sprite = demo.Icon(SkillIcons[i]);
            emblems[i].preserveAspect = true;
            skills[i] = Label(row.transform,Titles[i],80,5,240,36,21,Paper,true);
            rowLevels[i] = Label(row.transform,"",164,38,150,29,17,Dim);
            for(int j=0;j<3;j++)
            {
                var gem = gems[i,j] = Box(row.transform,85+24*j,47,12,12,Ink);
                gem.transform.localRotation = Quaternion.Euler(0,0,45);
            }
        }
        skillName = Label(evolutionBoard,"",366,3,480,40,26,Gold,true);
        source = Label(evolutionBoard,"",366,42,720,30,18,Dim);
        var wallet = Box(evolutionBoard,922,8,164,40,Slate).rectTransform;
        var shard = Box(wallet,9,3,30,34,Color.white);
        shard.sprite = player.Solar.Art.Shard();
        shard.preserveAspect = true;
        balance = Label(wallet,"",40,0,118,40,20,Gold,true,true);

        var atlas = Resources.Load<Texture2D>("EvolutionPreviews");
        for(int j=0;j<3;j++)
        {
            borders[j] = Box(evolutionBoard,366+j*244,80,232,258,Slate);
            var pane = Box(borders[j].transform,3,3,226,252,Slate).rectTransform;
            tiers[j] = Label(pane,"",0,0,226,37,17,Paper,true,true);
            var preview = previews[j] = new GameObject("Combat preview",typeof(RawImage)).GetComponent<RawImage>();
            Place(preview.rectTransform,pane,1,37,224,112);
            preview.texture = atlas;
            preview.raycastTarget = false;
            forms[j] = Label(pane,"",4,153,218,36,20,Gold,true,true);
            forms[j].resizeTextForBestFit = true;
            forms[j].resizeTextMinSize = 15;
            forms[j].resizeTextMaxSize = 20;
            effects[j] = Label(pane,"",2,188,222,60,18,Paper,false,true);
            effects[j].resizeTextForBestFit = true;
            effects[j].resizeTextMinSize = 16;
            effects[j].resizeTextMaxSize = 18;
        }
        spend = Box(evolutionBoard,366,350,720,60,Selected);
        confirm = Label(spend.transform,"",4,0,712,60,19,Paper,true,true);
        BuildShardAnimation();
        evolutionBoard.gameObject.SetActive(false);
    }

    private void DrawEvolution()
    {
        var progress = player.Evolution;
        for (int i=0;i<Titles.Length;i++)
        {
            var key = (EvolutionSkill)i;
            int rank = progress.Rank(key);
            skillRows[i].color = i==choice ? Selected : Slate;
            emblems[i].color = rank>0 || i==choice ? Color.white : Dim;
            skills[i].color = i==choice ? Gold : Paper;
            rowLevels[i].text = rank==0 ? "Chưa học" : rank==3 ? "Tối đa" : $"Cấp {rank}";
            rowLevels[i].color = rank==0 ? Dim : SkillColor(key);
            for(int j=0;j<3;j++)
                gems[i,j].color = j < rank ? SkillColor(key) : Ink;
        }
        var skill = (EvolutionSkill)choice;
        int level = progress.Rank(skill);
        balance.text = $"{progress.Available} mảnh";
        skillName.text = Titles[choice];
        skillName.color = SkillColor(skill);
        source.text = level==3 ? "Đã mở cả ba hình thái" :
            skill==EvolutionSkill.Eclipse ? "Mỗi cấp cần 1 mảnh tiến hóa" :
            progress.HasBook(skill) ? "Đã nhận 1 cấp từ sách của " + Sources[choice] :
            $"Dùng 1 mảnh hoặc nhận sách từ {Sources[choice]} để tăng 1 cấp";
        for(int j=0;j<3;j++)
        {
            bool current = j+1==level;
            bool next = j==level;
            borders[j].color = current ? Mint : next ? Gold : Slate;
            tiers[j].color = current ? Mint : next ? Gold : Dim;
            tiers[j].text = $"CẤP {j+1}" + (current ? "   HIỆN TẠI" : next ? "   KẾ TIẾP" : j<level ? "   ĐÃ HỌC" : "");
            // Columns are ranks, rows follow EvolutionSkill from the top.
            previews[j].uvRect = new Rect(j/3f,(Titles.Length-1-choice)/(float)Titles.Length,1f/3,1f/Titles.Length);
            forms[j].text = Forms[choice,j];
            forms[j].color = SkillColor(skill);
            effects[j].text = Effects[choice,j];
        }
        spend.color = confirming ? Gold : level==3 || progress.Available==0 ? Slate : Selected;
        confirm.color = confirming ? Ink : level==3 ? Mint : Paper;
        confirm.text =
            level==3 ? "Đã đạt cấp tối đa" :
            progress.Available==0 ? "Hết mảnh   ·   Đánh mở rương rồi nhặt mảnh tiến hóa" :
            confirming ? $"Dùng 1 mảnh cho {Forms[choice,level]}?  Chỉ đặt lại khi chơi mới.\nJ   Xác nhận      Esc   Hủy" :
            "J    " + (level==0 ? "Học cấp 1" : $"Nâng lên cấp {level+1}") + "     ·     1 mảnh";
    }

    private void ChooseEvolution()
    {
        FinishEvolution();
        var skill = (EvolutionSkill)choice;
        if (player.Evolution.Available<1 || player.Evolution.Rank(skill)>=3)
        {
            GameAudio.Play("Deny");
            return;
        }
        if (!confirming) { confirming=true; DrawEvolution(); return; }
        confirming=false;
        if (player.Evolution.Spend(player,skill))
        {
            GameAudio.Play("Select");
            if (skill==EvolutionSkill.Eclipse) showSolar=true;
            evolutionTime = Time.unscaledTime;
            player.GetComponent<BloodSlash>().RefreshRanks();
            RefreshStats();
        }
        DrawEvolution();
        AnimateEvolution();
    }
}
