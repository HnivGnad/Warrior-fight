using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// Runs before the field guide, so Escape is consumed by the topmost screen.
[DefaultExecutionOrder(-150)]
public sealed class GameMenu : MonoBehaviour
{
    [Serializable] public class HeroEntry
    {
        public string id, displayName;
        public Sprite[] idle;
    }

    public Sprite valley, bridge, oak;
    public HeroEntry[] roster;
    public static bool Paused { get; private set; }
    private enum Page { Main, Pause, Volume, Confirm, Heroes, Defeat }
    private Page page;
    private Player hero;
    private GameAudio mix;
    private RectTransform root, panel;
    private Font font;
    private Image portrait;
    private Text caption;
    private Texture2D logo;
    private readonly RectTransform[] sparks = new RectTransform[26];
    private readonly Image[] rows = new Image[4], meters = new Image[3];
    private readonly Text[] labels = new Text[4], values = new Text[3];
    private readonly Image[] pointers = new Image[4];
    private int selected, count, fighter;
    private bool loading, fading;
    private float deathTime;
    private Image veil;
    private static readonly Color Ember = new Color32(255,133,100,255);
    private Vector2 lastMouse;
    private static readonly Color Ink = new Color32(8,17,36,255);
    private static readonly Color Mint = new Color32(129,243,220,255);
    private static readonly Color Gold = new Color32(255,199,91,255);
    private static readonly Color Paper = new Color32(255,243,208,255);
    private static readonly Color Muted = new Color32(144,170,191,255);
    private bool Title => !hero;

    private void Start()
    {
        hero = GetComponent<Player>();
        mix = GetComponent<GameAudio>();
#if UNITY_WEBGL
        font = Resources.Load<Font>("BeVietnamPro-Bold");
#else
        font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
#endif
        if (Title)
        {
            fighter = Mathf.Max(0,Array.FindIndex(roster,h=>h.id==Campaign.Character));
            Build();
            Show(Page.Main);
        }
        else hero.GetComponent<Entity_Health>().Died += BeginDefeat;
    }

    private static RectTransform Place(GameObject obj, Transform parent, float x,float y,float w,float h)
    {
        var r = (RectTransform)obj.transform;
        r.SetParent(parent,false);
        r.anchorMin = r.anchorMax = r.pivot = Vector2.up;
        r.sizeDelta = new Vector2(w,h);
        r.anchoredPosition = new Vector2(x,-y);
        return r;
    }

    private static Image Box(Transform parent,float x,float y,float w,float h,Color color,Sprite art=null)
    {
        var go = new GameObject(art ? art.name : "Panel",typeof(Image));
        Place(go,parent,x,y,w,h);
        var img = go.GetComponent<Image>();
        img.sprite = art;
        img.color = color;
        img.raycastTarget = false;
        return img;
    }

    private Text Label(Transform parent,string message,float x,float y,float w,float h,int size,Color color,bool center=false)
    {
        var go = new GameObject("Label",typeof(Text));
        Place(go,parent,x,y,w,h);
        var text = go.GetComponent<Text>();
        text.text=message; text.font=font;
#if !UNITY_WEBGL
        text.fontStyle=FontStyle.Bold;
#endif
        text.fontSize=size; text.color=color; text.raycastTarget=false;
        text.alignment=center ? TextAnchor.MiddleCenter : TextAnchor.MiddleLeft;
        return text;
    }

    private void Build()
    {
        var canvas = new GameObject("Menu",typeof(Canvas),typeof(CanvasScaler)).GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingLayerName = "Player";
        canvas.sortingOrder = 500;
        var scale = canvas.GetComponent<CanvasScaler>();
        scale.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scale.referenceResolution = new Vector2(1280,720);
        scale.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
        root = Place(new GameObject("Stage",typeof(RectTransform)),canvas.transform,0,0,1280,720);
        root.anchorMin = root.anchorMax = root.pivot = Vector2.one*.5f;
        veil=Box(root,-2000,-2000,5280,4720,Title ? Ink : new Color(.02f,.05f,.12f,.75f));
        if (Title)
        {
            Box(root,-88,-62,1710,962,Color.white,valley);
            Box(root,615,448,792,164,Color.white,bridge);
            Box(root,1080,68,525,537,new Color(.61f,.76f,.8f),oak);
            portrait=Box(root,0,0,414,264,Color.white);
            portrait.rectTransform.anchoredPosition=new Vector2(1074,-286);
            portrait.rectTransform.localScale=new Vector3(-1,1,1);
            for(int i=0;i<sparks.Length;i++)
                sparks[i]=Box(root,0,0,i%3==0?5:3,i%3==0?5:3,Mint).rectTransform;
            Box(root,781,634,260,42,new Color(.02f,.07f,.14f,.86f));
            caption=Label(root,"",781,633,260,42,19,Paper,true);
            MakeLogo();
        }
    }

    // Hand-lettered five-column bitmap. Render once at native pixel density.
    private void MakeLogo()
    {
        string letters="WARIOFGHT";
        string[] glyphs={"11111115151f1b","0e11111f111111","1e11111e141211","1f04040404041f",
            "0e11111111110e","1f10101e101010","0f10101311110f","1111111f111111","1f040404040404"};
        logo=new Texture2D(48,23,TextureFormat.RGBA32,false){filterMode=FilterMode.Point};
        logo.SetPixels32(new Color32[48*23]);
        for(int row=0;row<2;row++)
        {
            string word=row==0?"WARRIOR":"FIGHT";
            for(int layer=2;layer>=0;layer--)
            for(int i=0;i<word.Length;i++)
            for(int y=0;y<7;y++)
            {
                int bits=Convert.ToInt32(glyphs[letters.IndexOf(word[i])].Substring(y*2,2),16);
                for(int x=0;x<5;x++)
                {
                    if ((bits & (16>>x))==0) continue;
                    int u=3+i*6+x+row*6, v=21-y-row*10;
                    if(layer==2)
                    {
                        for(int a=-1;a<=1;a++)for(int b=-2;b<=1;b++)logo.SetPixel(u+a,v+b,Ink);
                    }
                    else logo.SetPixel(u,v-layer,layer==1 ? new Color32(140,65,41,255) :
                        row==0 ? Color.Lerp(Paper,Gold,y/6f) : Color.Lerp(Gold,new Color32(255,112,65,255),y/6f));
                }
            }
        }
        logo.Apply();
        var go=new GameObject("Warrior Fight",typeof(RawImage));
        Place(go,root,76,54,480,230);
        go.GetComponent<RawImage>().texture=logo;
        for(int i=0;i<2;i++)Box(root,106+i*348,200,55,5,Gold);
    }

    private void Show(Page next)
    {
        page=next;
        if(panel){panel.gameObject.SetActive(false);Destroy(panel.gameObject);}
        bool lost=next==Page.Defeat;
        bool home=next==Page.Main;
        bool audio=next==Page.Volume;
        bool confirm=next==Page.Confirm;
        bool pick=next==Page.Heroes;
        int w=audio?550:460;
        int h=audio?432:350;
        int x=Title?316-w/2:640-w/2;
        int y=Title?298:185;
        if(Title && audio)y=265;
        panel=Box(root,x,y,w,h,new Color32(7,18,37,241)).rectTransform;
        Box(panel,0,0,w,3,lost?Ember:Mint);
        Box(panel,0,h-3,w,3,new Color32(40,85,106,255));
        foreach(int edge in new[]{0,w-7}) Box(panel,edge,0,7,7,Paper);
        string title=lost?"BẠN ĐÃ TỬ TRẬN":audio?"ÂM THANH":confirm?"BẮT ĐẦU LẠI?":pick?"CHỌN NHÂN VẬT":home?
            (Campaign.HasSave ? Campaign.Names[Campaign.SavedMap] : "HÀNH TRÌNH MỚI"):"TẠM DỪNG";
        Label(panel,title,8,12,w-16,41,lost?28:22,lost?Ember:Mint,true);
        if(lost) Label(panel,"Chơi lại từ đầu màn",8,55,w-16,48,20,Paper,true);
        string[] options=lost?new[]{"Chơi tiếp","Về trang chính"}:audio?new[]{"Tổng","Nhạc nền","Hiệu ứng","Quay lại"}:
            confirm?new[]{"Giữ tiến độ","Chơi mới"}:pick?new[]{"Bắt đầu","Quay lại"}:
            home?new[]{"Tiếp tục","Chơi mới","Âm thanh"}:new[]{"Tiếp tục","Âm thanh","Về trang chủ"};
        count=options.Length;
        selected=home && !Campaign.HasSave ? 1 : 0;
        if(confirm) Label(panel,"Tiến độ và kỹ năng hiện tại sẽ bị xóa.",8,57,w-16,54,20,Paper,true);
        if(pick) Label(panel,"A   ‹    "+roster[fighter].displayName+"    ›   D",8,57,w-16,54,22,Paper,true);
        for(int i=0;i<count;i++)
        {
            int top= (confirm||pick||lost?126:63)+i*(audio?78:72);
            rows[i]=Box(panel,25,top,w-50,audio?70:60,Ink);
            var r=rows[i].rectTransform;
            pointers[i]=Box(r,16,audio?30:25,10,10,Gold);
            pointers[i].rectTransform.localRotation=Quaternion.Euler(0,0,45);
            labels[i]=Label(r,options[i],44,audio&&i<3?0:1,w-100,audio&&i<3?41:58,23,Paper);
            if(audio && i<3)
            {
                values[i]=Label(r,"",w-150,0,85,41,20,Paper,true);
                Box(r,44,46,w-128,10,new Color32(4,15,28,255));
                meters[i]=Box(r,44,46,0,10,Mint);
            }
        }
        Label(panel,audio?"A / D   Điều chỉnh      Esc   Quay lại":"W / S   Di chuyển          J   Chọn",0,h-53,w,36,17,Muted,true);
        Paint();
    }

    private void Paint()
    {
        for(int i=0;i<count;i++)
        {
            bool selectedRow=selected==i;
            bool disabled=page==Page.Main && i==0 && !Campaign.HasSave;
            rows[i].color=selectedRow?new Color32(34,75,89,255):new Color32(16,35,56,255);
            labels[i].color=disabled?new Color32(92,111,130,255):selectedRow?Gold:Paper;
            pointers[i].enabled=selectedRow;
            if(page!=Page.Volume || i==3)continue;
            values[i].text=Mathf.RoundToInt(mix.Level(i)*100)+"%";
            meters[i].color=selectedRow?Gold:Mint;
            meters[i].rectTransform.sizeDelta=new Vector2(422*mix.Level(i),10);
        }
    }

    private void BeginDefeat()
    {
        if (loading || fading) return;
        if (!root) Build();
        root.gameObject.SetActive(true);
        if (panel) panel.gameObject.SetActive(false);
        veil.color = Color.clear;
        deathTime = Time.unscaledTime;
        fading = true;
    }

    private void Update()
    {
        if(loading)return;
        if(fading)
        {
            // Let the death pose play before pausing. Hit stop must not stall the fade.
            float t = Mathf.Clamp01((Time.unscaledTime - deathTime - .3f) / 1.15f);
            veil.color = new Color(.018f,.025f,.055f,Mathf.SmoothStep(0,.9f,t));
            if(t < 1) return;
            fading = false;
            hero.GetComponent<PlayerFeedback>().Resume();
            Paused = true;
            Time.timeScale = 0;
            Show(Page.Defeat);
            return;
        }
        var k=Keyboard.current;
        bool escape=k!=null && k.escapeKey.wasPressedThisFrame;
        if(!Title && !Paused)
        {
            if(!escape || hero.GetComponent<PlayerStatusPanel>().IsOpen || hero.GetComponent<Entity_Health>().IsDead)return;
            hero.GetComponent<PlayerFeedback>().Resume();
            hero.input.Disable();hero.Skills.ResetSequence();
            Paused=true;Time.timeScale=0;
            if(!root)Build();
            root.gameObject.SetActive(true);
            Show(Page.Pause);
            GameAudio.Play("Select");
            return;
        }
        if(Title)
        {
            var entry=roster[fighter];
            float t=Time.unscaledTime;
            portrait.sprite=entry.idle[(int)(t*6.6f)%entry.idle.Length];
            caption.text=entry.displayName;
            for(int i=0;i<sparks.Length;i++)
            {
                float a=t*.63f+i*9.27f;
                sparks[i].anchoredPosition=new Vector2(552+i*27+Mathf.Round(15*Mathf.Sin(a)),
                    -555+Mathf.Round(Mathf.Repeat(i*93+t*13,320)));
                sparks[i].GetComponent<Image>().color=new Color(.7f,1,.8f,.42f+.39f*Mathf.Sin(a));
            }
        }
        if(escape){Back();return;}
        int move=0,change=0;
        bool enter=false;
        if(k!=null)
        {
            if(k.wKey.wasPressedThisFrame||k.upArrowKey.wasPressedThisFrame)move=-1;
            if(k.sKey.wasPressedThisFrame||k.downArrowKey.wasPressedThisFrame)move=1;
            if(k.aKey.wasPressedThisFrame||k.leftArrowKey.wasPressedThisFrame)change=-1;
            if(k.dKey.wasPressedThisFrame||k.rightArrowKey.wasPressedThisFrame)change=1;
            enter=k.jKey.wasPressedThisFrame||k.enterKey.wasPressedThisFrame;
        }
        int old=selected;
        if(move!=0)
        {
            do selected=(selected+move+count)%count;
            while(page==Page.Main && selected==0 && !Campaign.HasSave);
        }
        var mouse=Mouse.current;
        if(mouse!=null)
        {
            var pos=mouse.position.ReadValue();
            bool click=mouse.leftButton.wasPressedThisFrame;
            if(pos!=lastMouse||click)
            for(int i=0;i<count;i++)
            {
                var r=rows[i].rectTransform;
                if(!RectTransformUtility.RectangleContainsScreenPoint(r,pos))continue;
                if(page==Page.Main && i==0 && !Campaign.HasSave)continue;
                selected=i;
                if(page==Page.Volume && i<3 && mouse.leftButton.isPressed)
                {
                    RectTransformUtility.ScreenPointToLocalPointInRectangle(r,pos,null,out Vector2 at);
                    Adjust((at.x-44)/422);
                }
                else if(click)enter=true;
            }
            lastMouse=pos;
        }
        if(old!=selected){Paint();GameAudio.Play("Tick",.45f);}
        if(change!=0 && page==Page.Volume && selected<3) Adjust(mix.Level(selected)+.05f*change);
        if(change!=0 && page==Page.Heroes)
        {
            fighter=(fighter+change+roster.Length)%roster.Length;
            Show(Page.Heroes);
        }
        if(enter)Accept();
    }

    private void Adjust(float value)
    {
        mix.SetLevel(selected,Mathf.Round(value*100)/100);
        Paint();GameAudio.Play("Tick",.5f);
    }

    private void Back()
    {
        if(page==Page.Main || page==Page.Defeat)return;
        GameAudio.Play("Back");
        PlayerPrefs.Save();
        if(page==Page.Pause)Resume();
        else Show(Title?Page.Main:Page.Pause);
    }

    private void Accept()
    {
        if (page == Page.Defeat)
        {
            loading = true;
            Paused = false;
            GameAudio.Play("Select");
            if (selected == 0) Campaign.Retry();
            else Campaign.Home();
            return;
        }
        if(page==Page.Volume){if(selected==3)Back();return;}
        if((page==Page.Confirm && selected==0)||(page==Page.Heroes && selected==1)){Back();return;}
        GameAudio.Play("Select");
        if(page==Page.Pause)
        {
            if(selected==0)Resume();
            else if(selected==1)Show(Page.Volume);
            else { loading=true;Paused=false;Campaign.Home(); }
            return;
        }
        if(page==Page.Main && selected==2){Show(Page.Volume);return;}
        if(page==Page.Main && selected==1 && Campaign.HasSave){Show(Page.Confirm);return;}
        bool fresh=page!=Page.Main||selected==1;
        if(fresh && roster.Length>1 && page!=Page.Heroes){Show(Page.Heroes);return;}
        loading=true;
        Campaign.Begin(fresh,roster[fighter].id);
    }

    private void Resume()
    {
        root.gameObject.SetActive(false);
        Paused=false;Time.timeScale=1;
        hero.input.Enable();hero.Skills.ResetSequence();
    }

    private void OnDestroy()
    {
        if(Paused){Paused=false;Time.timeScale=1;}
        if(root)Destroy(root.parent.gameObject);
        if(logo)Destroy(logo);
    }
}
