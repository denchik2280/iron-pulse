using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace IronPulse
{
    internal sealed class IPGridMenu
    {
        enum Page { Home, Settings, Credits, Pause, Result, Closed }
        enum ControlKind { Action, Step, Bar }
        struct Control
        {
            public Rect Area;
            public int Row, Step;
            public ControlKind Kind;
        }
        readonly IPGame game;
        readonly IPGridArena arena;
        readonly IPGridRun run;
        Page page, backPage;
        int focus, lastVolume = 20;
        readonly List<Control> controls = new List<Control>(16);
        Vector2 pointer;
        int pressed = -1;
        readonly int[] values = new int[4];
        static readonly string[] Keys = { "Volume", "Mouse", "FieldOfView", "RenderHeight" };
        static readonly string[] Names = { "Громкость", "Чувствительность мыши", "Поле зрения", "Высота кадра" };
        static readonly int[] Maxima = { 20, 45, 20, 2 }, Defaults = { 20, 15, 12, 1 }, Heights = { 720, 1080, 1440 };
        static readonly Color Ink = new Color(.032f,.048f,.07f,.97f);
        static readonly Color Paper = new Color(.93f,.96f,.96f);
        static readonly Color Muted = new Color(.67f,.75f,.79f);
        static readonly Color Ice = new Color(.43f,.94f,.94f);
        static readonly Color Line = new Color(.23f,.31f,.36f);
        static readonly Color Wash = new Color(.085f,.13f,.16f,.98f);
        GUIStyle body, mono, display;
        public bool Visible => page != Page.Closed;
        public bool ShowingResult => page == Page.Result;

        internal IPGridMenu(IPGame game, IPGridArena arena, IPGridRun run)
        {
            this.game = game; this.arena = arena; this.run = run;
            for (int i = 0; i < values.Length; i++)
                values[i] = Mathf.Clamp(PlayerPrefs.GetInt("IronPulse.Grid." + Keys[i], Defaults[i]), 0, Maxima[i]);
            Apply();
            ShowHome();
        }

        void Apply() => game.ApplyGridSettings(values[0] / 20f, (.25f + values[1] * .05f), 70 + values[2]*2, Heights[values[3]]);

        void SetValue(int row, int value)
        {
            value = Mathf.Clamp(value, 0, Maxima[row]);
            if (values[row] == value) return;
            values[row] = value;
            Apply();
            PlayerPrefs.SetInt("IronPulse.Grid." + Keys[row], value);
            PlayerPrefs.Save();
        }

        string ValueText(int row)
        {
            switch (row)
            {
                case 0: return values[0] * 5 + "%";
                case 1: return (25 + values[1] * 5) + "%";
                case 2: return (70 + values[2] * 2) + "°";
                default: return Heights[values[3]] + "p";
            }
        }

        static GUIStyle Style(Font font, FontStyle weight = FontStyle.Normal) =>
            new GUIStyle { font = font, fontStyle = weight, alignment = TextAnchor.MiddleLeft, clipping = TextClipping.Clip };

        void Fonts()
        {
            if (body != null) return;
            body = Style(Font.CreateDynamicFontFromOSFont(new[]{"Segoe UI","Arial","DejaVu Sans"},24));
            mono = Style(Font.CreateDynamicFontFromOSFont(new[]{"Consolas","DejaVu Sans Mono","Arial"},18));
            display = Style(body.font, FontStyle.Bold);
        }

        void Open(Page next) { page = next; focus = 0; pressed = -1; controls.Clear(); }
        internal void ShowHome() => Open(Page.Home);
        internal void ShowPause() => Open(Page.Pause);
        internal void ShowResult() => Open(Page.Result);
        internal void Close() => Open(Page.Closed);

        internal void Shortcuts(Keyboard keys)
        {
            if (keys == null) return;
            if (keys.mKey.wasPressedThisFrame)
            {
                if (values[0] > 0) { lastVolume = values[0]; SetValue(0,0); }
                else SetValue(0,lastVolume);
            }
            if (keys.f2Key.wasPressedThisFrame) SetValue(3,(values[3]+1)%Heights.Length);
        }

        void Preview(int delta) => arena.Show((arena.Index + delta + arena.Decks.Length) % arena.Decks.Length);

        void Back()
        {
            if (page == Page.Settings || page == Page.Credits) Open(backPage);
            else if (page == Page.Pause) game.SetPause(false);
            else if (page == Page.Result) game.ReturnToTitle();
        }

        int ActionCount => page == Page.Home || page == Page.Settings ? 5 : page == Page.Pause ? 3 : page == Page.Result ? 2 : 1;

        internal void HandleInput(Keyboard keys, Mouse mouse)
        {
            if (HandlePointer(mouse)) return;
            if (keys == null) return;
            if (keys.escapeKey.wasPressedThisFrame) { Back(); return; }
            bool prev = keys.upArrowKey.wasPressedThisFrame || (keys.tabKey.wasPressedThisFrame && keys.shiftKey.isPressed);
            bool next = keys.downArrowKey.wasPressedThisFrame || (keys.tabKey.wasPressedThisFrame && !keys.shiftKey.isPressed);
            if (prev || next) focus = (focus + (prev ? -1 : 1) + ActionCount) % ActionCount;
            int step = keys.rightArrowKey.wasPressedThisFrame ? 1 : keys.leftArrowKey.wasPressedThisFrame ? -1 : 0;
            if (step != 0)
            {
                if (page == Page.Home) Preview(step);
                if (page == Page.Settings && focus < 4) SetValue(focus,values[focus]+step);
            }
            if (keys.enterKey.wasPressedThisFrame || keys.numpadEnterKey.wasPressedThisFrame) Activate(focus);
            if (page == Page.Result && keys.rKey.wasPressedThisFrame) game.Restart();
        }

        bool HandlePointer(Mouse mouse)
        {
            if (mouse == null) return false;
            var raw = mouse.position.ReadValue();
            float scale = Mathf.Min(Screen.width/1280f, Screen.height/720f);
            pointer = new Vector2((raw.x-Screen.width*.5f)/scale+640f, (Screen.height*.5f-raw.y)/scale+360f);
            if (mouse.leftButton.wasPressedThisFrame)
            {
                pressed = -1;
                for (int i = 0; i < controls.Count; i++)
                    if (controls[i].Area.Contains(pointer)) { pressed = i; focus = controls[i].Row; break; }
            }
            if (pressed < 0 || pressed >= controls.Count) return false;
            var control = controls[pressed];
            if (control.Kind == ControlKind.Bar)
            {
                float fraction = Mathf.InverseLerp(control.Area.xMin,control.Area.xMax,pointer.x);
                SetValue(control.Row,Mathf.RoundToInt(fraction*Maxima[control.Row]));
            }
            if (!mouse.leftButton.wasReleasedThisFrame) return false;
            pressed = -1;
            if (!control.Area.Contains(pointer)) return false;
            if (control.Kind == ControlKind.Action) Activate(control.Row);
            if (control.Kind == ControlKind.Step) SetValue(control.Row,values[control.Row]+control.Step);
            return true;
        }

        void Register(Rect area, int row, ControlKind kind = ControlKind.Action, int step = 0)
        {
            if (Event.current.type == EventType.Repaint)
                controls.Add(new Control { Area=area, Row=row, Kind=kind, Step=step });
        }

        void Activate(int index)
        {
            switch (page)
            {
                case Page.Home:
                    if (index == 0) game.BeginRun();
                    else if (index == 1 || index == 2) { backPage = page; Open(index == 1 ? Page.Settings : Page.Credits); }
                    else Preview(index == 3 ? -1 : 1);
                    break;
                case Page.Settings:
                    if (index == 4) Back();
                    break;
                case Page.Credits: Back(); break;
                case Page.Pause:
                    if (index == 0) game.SetPause(false);
                    else if (index == 1) { backPage = page; Open(Page.Settings); }
                    else game.ReturnToTitle();
                    break;
                case Page.Result:
                    if (index == 0) game.Restart(); else game.ReturnToTitle();
                    break;
            }
        }

        static void Fill(float x,float y,float width,float height,Color color)
        {
            GUI.color = color; GUI.DrawTexture(new Rect(x,y,width,height),Texture2D.whiteTexture); GUI.color = Color.white;
        }

        static void Type(float x,float y,float width,float height,string value,GUIStyle style,int size,Color color,
                         TextAnchor anchor = TextAnchor.MiddleLeft)
        {
            style.fontSize = size; style.normal.textColor = color; style.alignment = anchor;
            GUI.Label(new Rect(x,y,width,height),value,style);
        }

        static void Stroke(Vector2 a,Vector2 b,float thickness,Color color)
        {
            var old = GUI.matrix;
            var rotation = Quaternion.Euler(0,0,Mathf.Atan2(b.y-a.y,b.x-a.x)*Mathf.Rad2Deg);
            GUI.matrix = old * Matrix4x4.TRS(new Vector3(a.x,a.y,0),rotation,Vector3.one);
            Fill(0,-thickness*.5f,Vector2.Distance(a,b),thickness,color);
            GUI.matrix = old;
        }

        void Pulse(float x,float y, Color color)
        {
            var p = new Vector2(x,y);
            Stroke(p,p+new Vector2(9,0),2,color);
            Stroke(p+new Vector2(9,0),p+new Vector2(14,-9),2,color);
            Stroke(p+new Vector2(14,-9),p+new Vector2(18,7),2,color);
            Stroke(p+new Vector2(18,7),p+new Vector2(23,-2),2,color);
            Stroke(p+new Vector2(23,-2),p+new Vector2(32,-2),2,color);
        }

        void Button(int id, float x,float y,float w,string title,string hint = "",bool primary = false)
        {
            var r = new Rect(x,y,w,54);
            bool hover = r.Contains(pointer);
            bool active = hover || id == focus;
            Color fg = primary ? Ink : Paper;
            Fill(x,y,w,54,primary ? (hover ? Color.white : Ice) : active ? Wash : new Color(.095f,.13f,.16f,.65f));
            if (!primary && active) Fill(x,y,3,54,Ice);
            Type(x+18,y,w-47,54,title,body,23,fg);
            Type(x+w-115,y,96,54,hint,mono,15,primary ? Ink : Muted,TextAnchor.MiddleRight);
            Register(r,id);
        }

        void PageTitle(string title,string section)
        {
            Pulse(52,69,Ice);
            Type(99,51,360,34,section,mono,15,Ice);
            Type(48,122,570,80,title,display,51,Paper);
        }

        internal void Draw()
        {
            Fonts();
            if (Event.current.type == EventType.Repaint) controls.Clear();
            var visiblePage = page;
            float scale = Mathf.Min(Screen.width/1280f, Screen.height/720f);
            float extraX = (Screen.width/scale-1280)*.5f, extraY = (Screen.height/scale-720)*.5f;
            float side = page == Page.Home ? 429 : 516;
            Fill(-extraX,-extraY,1280+2*extraX,720+2*extraY,new Color(.02f,.032f,.06f,game.HasBegun ? .49f : .07f));
            Fill(-extraX,-extraY,side+extraX,720+2*extraY,Ink);
            Fill(side,0,1,720,new Color(.52f,.83f,.88f,.55f));
            switch (visiblePage)
            {
                case Page.Home: DrawHome(); break;
                case Page.Settings: DrawSettings(); break;
                case Page.Credits:
                    PageTitle("Автор","IRON PULSE");
                    Type(50,263,390,40,"РАЗРАБОТКА ИГРЫ",mono,16,Ice);
                    Type(46,298,445,115,"WillZ",display,84,Paper);
                    Fill(52,437,396,1,Line);
                    Button(0,52,554,396,"Назад","ESC");
                    break;
                case Page.Pause:
                    PageTitle("Пауза","IRON PULSE");
                    Type(52,211,415,36,"Волна " + game.Wave.ToString("00") + "   /   " + arena.Layout.Name,body,23,Muted);
                    Button(0,52,287,396,"Продолжить","ESC",true);
                    Button(1,52,355,396,"Настройки");
                    Button(2,52,423,396,"В главное меню");
                    Fill(52,518,396,1,Line);
                    Type(52,539,425,65,"WASD   движение       SHIFT   рывок\nЛКМ    огонь          1–3     оружие\nE      добивание      F       удар / ульта",mono,15,Muted);
                    break;
                case Page.Result:
                    PageTitle("Забег окончен","IRON PULSE");
                    Type(52,230,390,35,"ЗАЧИЩЕНО ВОЛН",mono,16,Ice);
                    Type(46,253,340,122,run.Cleared.ToString("00"),display,93,Paper);
                    Type(52,382,430,45,"Устранено  " + game.Kills + "     Очки  " + game.Score,mono,19,Paper);
                    Type(52,425,430,32,"Личный рекорд  " + run.Best,mono,17,Muted);
                    Button(0,52,511,396,"Ещё раз","R",true);
                    Button(1,52,579,396,"В главное меню","ESC");
                    break;
            }
        }

        void DrawHome()
        {
            Pulse(52,67,Ice);
            Type(100,50,312,34,"БЕСКОНЕЧНЫЕ ВОЛНЫ",mono,15,Ice);
            Type(45,109,365,106,"IRON",display,88,Paper);
            Type(45,190,374,105,"PULSE",display,88,Ice);
            Fill(52,324,322,1,Line);
            Type(52,334,330,68,"Зачисти арену, чтобы перейти\nк следующей волне.",body,21,Paper);
            Button(0,52,431,322,"Старт","ENTER   →",true);
            Button(1,52,499,322,"Настройки","±");
            Button(2,52,563,322,"Автор","WillZ");
            Type(52,651,335,35,"ЛИЧНЫЙ РЕКОРД     " + run.Best.ToString("00"),mono,15,Muted);

            var layout = arena.Layout;
            Fill(746,541,490,138,new Color(.032f,.048f,.07f,.91f));
            Fill(746,541,490,2,layout.Accent);
            Type(766,555,340,26,"СТАРТОВАЯ АРЕНА   " + (arena.Index+1).ToString("00") + " / " + arena.Decks.Length.ToString("00"),mono,14,layout.Accent);
            Type(764,578,335,51,layout.Name,body,36,Paper);
            Type(766,635,450,28,layout.Description,body,16,Muted);
            Arrow(3,1116,"‹"); Arrow(4,1171,"›");
        }

        void Arrow(int id,float x,string glyph)
        {
            var r = new Rect(x,584,45,43);
            bool active = r.Contains(pointer) || focus == id;
            Fill(x,584,45,43,active ? Ice : Wash);
            Type(x,581,45,43,glyph,body,36,active ? Ink : Paper,TextAnchor.MiddleCenter);
            Register(r,id);
        }

        void DrawSettings()
        {
            PageTitle("Настройки","IRON PULSE");
            for (int i = 0; i < values.Length; i++)
            {
                float y = 220 + i * 75;
                var row = new Rect(50,y,410,67);
                if (row.Contains(pointer) || focus == i) Fill(49,y,3,51,Ice);
                Type(63,y,238,32,Names[i],body,20,Paper);
                Type(280,y,77,32,ValueText(i),mono,18,Ice,TextAnchor.MiddleRight);
                Fill(64,y+43,290,3,Line);
                Fill(64,y+43,290*values[i]/Maxima[i],3,Ice);
                var bar = new Rect(64,y+32,290,23);
                Register(bar,i,ControlKind.Bar);
                StepButton(i,-1,371,y); StepButton(i,1,418,y);
            }
            Button(4,52,555,406,"Назад","ESC");
        }

        void StepButton(int row,int step,float x,float y)
        {
            var r = new Rect(x,y,38,38);
            bool hover = r.Contains(pointer);
            Fill(x,y,38,38,hover ? Ice : Wash);
            Type(x,y-1,38,38,step < 0 ? "−" : "+",body,24,hover ? Ink : Paper,TextAnchor.MiddleCenter);
            Register(r,row,ControlKind.Step,step);
        }

        internal void DrawTransition()
        {
            Fonts();
            if (run.BetweenWaves)
            {
                Fill(408,159,464,101,Ink);
                Fill(408,159,4,101,Ice);
                Type(417,171,446,42,"Волна зачищена",body,31,Paper,TextAnchor.MiddleCenter);
                Type(417,217,446,26,"СМЕНА АРЕНЫ ЧЕРЕЗ   " + Mathf.CeilToInt(run.BreakRemaining),mono,16,Ice,TextAnchor.MiddleCenter);
            }
            float alpha = run.BetweenWaves ? Mathf.Clamp01(1f-run.BreakRemaining/.25f) : run.Reveal;
            if (alpha > 0) Fill(-1280,-720,3840,2160,new Color(.036f,.077f,.105f,alpha));
        }
    }
}
