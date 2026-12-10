// LunaDeskPet v0.2.4 — fan-made desktop companion, C# 5 / .NET Framework 4.x.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Threading;
using System.Media;
using System.Globalization;
using System.Windows.Forms;
using Timer = System.Windows.Forms.Timer;

[assembly: AssemblyTitle("LunaDeskPet")]
[assembly: AssemblyDescription("Unofficial Luna desktop companion and local aim trainer")]
[assembly: AssemblyVersion("0.2.4.0")]
namespace LunaDeskPet {
    static class Native {
        internal const int WS_EX_LAYERED=0x80000, WS_EX_TOOLWINDOW=0x80, WS_EX_NOACTIVATE=0x08000000;
        [StructLayout(LayoutKind.Sequential)] internal struct POINT { public int X,Y; public POINT(int x,int y){X=x;Y=y;} }
        [StructLayout(LayoutKind.Sequential)] internal struct RECT { public int L,T,R,B; }
        [StructLayout(LayoutKind.Sequential)] internal struct SIZE { public int X,Y; public SIZE(int x,int y){X=x;Y=y;} }
        [StructLayout(LayoutKind.Sequential,Pack=1)] internal struct BLEND { public byte Op,Flags,Alpha,Format; }
        [StructLayout(LayoutKind.Sequential)] internal struct BMI { public uint Size; public int W,H; public ushort Planes,Bpp; public uint Compression,ImageSize; public int XPels,YPels; public uint Used,Important; }
        [DllImport("user32.dll",SetLastError=true)] internal static extern bool UpdateLayeredWindow(IntPtr hwnd,IntPtr dst,ref POINT pos,ref SIZE size,IntPtr src,ref POINT origin,uint key,ref BLEND blend,uint flags);
        [DllImport("user32.dll")] internal static extern IntPtr GetDC(IntPtr hwnd);
        [DllImport("user32.dll")] internal static extern int ReleaseDC(IntPtr hwnd,IntPtr dc);
        [DllImport("gdi32.dll",SetLastError=true)] internal static extern IntPtr CreateCompatibleDC(IntPtr dc);
        [DllImport("gdi32.dll",SetLastError=true)] internal static extern IntPtr CreateDIBSection(IntPtr dc,ref BMI bmi,uint usage,out IntPtr bits,IntPtr section,uint offset);
        [DllImport("gdi32.dll")] internal static extern IntPtr SelectObject(IntPtr dc,IntPtr obj);
        [DllImport("gdi32.dll")] internal static extern bool DeleteObject(IntPtr obj);
        [DllImport("gdi32.dll")] internal static extern bool DeleteDC(IntPtr dc);
        [DllImport("user32.dll",SetLastError=true)] internal static extern bool RegisterHotKey(IntPtr hwnd,int id,uint modifiers,uint key);
        [DllImport("user32.dll")] internal static extern bool UnregisterHotKey(IntPtr hwnd,int id);
        [DllImport("user32.dll")] internal static extern short GetAsyncKeyState(int key);
        [DllImport("user32.dll")] internal static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll",SetLastError=true)] internal static extern bool GetWindowRect(IntPtr hwnd,out RECT rect);
        [DllImport("user32.dll",EntryPoint="GetWindowLongW",SetLastError=true)] internal static extern int GetWindowLong(IntPtr hwnd,int index);
        [DllImport("user32.dll")] internal static extern bool SetForegroundWindow(IntPtr hwnd);
        [DllImport("user32.dll")] internal static extern bool SetProcessDpiAwarenessContext(IntPtr context);
        [DllImport("user32.dll")] internal static extern bool SetProcessDPIAware();
        [DllImport("user32.dll")] internal static extern IntPtr WindowFromPoint(POINT point);
        internal static bool MouseHeld(){foreach(int k in new int[]{1,2,4,5,6}) if((GetAsyncKeyState(k)&0x8000)!=0)return true;return false;}
        internal static void Dpi(){try{if(SetProcessDpiAwarenessContext(new IntPtr(-4)))return;}catch(EntryPointNotFoundException){} try{SetProcessDPIAware();}catch(EntryPointNotFoundException){}}
    }
    // Premultiplied, top-down 32-bit DIB. No screenshots and no simulated input.
    sealed class Surface : IDisposable {
        IntPtr dc,dib,old,bits; Bitmap bmp; readonly int w,h;
        public Surface(int width,int height){
            w=width;h=height;
            if(w<=0||h<=0||(long)w*h>40000000)throw new InvalidOperationException("屏幕范围过大，训练未启动。");
            IntPtr screen=Native.GetDC(IntPtr.Zero);
            try{
                dc=Native.CreateCompatibleDC(screen);
                Native.BMI bmi=new Native.BMI();bmi.Size=(uint)Marshal.SizeOf(typeof(Native.BMI));bmi.W=w;bmi.H=-h;bmi.Planes=1;bmi.Bpp=32;
                dib=Native.CreateDIBSection(screen,ref bmi,0,out bits,IntPtr.Zero,0);
                if(dc==IntPtr.Zero||dib==IntPtr.Zero||bits==IntPtr.Zero)throw new System.ComponentModel.Win32Exception();
                old=Native.SelectObject(dc,dib);if(old==IntPtr.Zero||old==new IntPtr(-1))throw new System.ComponentModel.Win32Exception();
                bmp=new Bitmap(w,h,w*4,PixelFormat.Format32bppPArgb,bits);
            }catch{Dispose();throw;}finally{Native.ReleaseDC(IntPtr.Zero,screen);}
        }
        public void Draw(IntPtr hwnd,Point pos,byte baseAlpha,Action<Graphics> paint){
            using(Graphics g=Graphics.FromImage(bmp)){
                g.CompositingMode=CompositingMode.SourceCopy;g.Clear(Color.FromArgb(baseAlpha,0,0,0));g.CompositingMode=CompositingMode.SourceOver;
                g.SmoothingMode=SmoothingMode.AntiAlias;g.InterpolationMode=InterpolationMode.HighQualityBicubic;g.PixelOffsetMode=PixelOffsetMode.HighQuality;g.TextRenderingHint=System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
                paint(g);g.Flush(FlushIntention.Sync);
            }
            // Game background must not have alpha=0, which would permit click-through.
            if(baseAlpha>0 && (Marshal.ReadByte(bits,3)==0||Marshal.ReadByte(bits,(w*h-1)*4+3)==0))throw new InvalidOperationException("输入遮罩初始化失败，已停止训练。");
            Native.POINT p=new Native.POINT(pos.X,pos.Y),o=new Native.POINT(0,0);Native.SIZE s=new Native.SIZE(w,h);Native.BLEND b=new Native.BLEND{Op=0,Flags=0,Alpha=255,Format=1};
            if(!Native.UpdateLayeredWindow(hwnd,IntPtr.Zero,ref p,ref s,dc,ref o,0,ref b,2))throw new System.ComponentModel.Win32Exception(Marshal.GetLastWin32Error());
        }
        public void Dispose(){if(bmp!=null){bmp.Dispose();bmp=null;}if(dc!=IntPtr.Zero&&old!=IntPtr.Zero&&old!=new IntPtr(-1))Native.SelectObject(dc,old);if(dib!=IntPtr.Zero)Native.DeleteObject(dib);if(dc!=IntPtr.Zero)Native.DeleteDC(dc);dc=dib=old=bits=IntPtr.Zero;}
    }
    abstract class LayerForm : Form {
        readonly bool passive;Surface surface;
        protected LayerForm(bool passive){this.passive=passive;AutoScaleMode=AutoScaleMode.None;FormBorderStyle=FormBorderStyle.None;ShowInTaskbar=false;TopMost=true;StartPosition=FormStartPosition.Manual;}
        protected override CreateParams CreateParams{get{CreateParams cp=base.CreateParams;cp.ExStyle|=Native.WS_EX_LAYERED|Native.WS_EX_TOOLWINDOW;if(passive)cp.ExStyle|=Native.WS_EX_NOACTIVATE;return cp;}}
        protected override bool ShowWithoutActivation{get{return passive;}}
        protected override void OnPaintBackground(PaintEventArgs e){}
        protected override void OnPaint(PaintEventArgs e){}
        protected void PaintLayer(byte alpha,Action<Graphics> paint){if(surface==null)surface=new Surface(Width,Height);surface.Draw(Handle,Location,alpha,paint);}
        protected void ResetSurface(){if(surface!=null){surface.Dispose();surface=null;}}
        protected override void Dispose(bool disposing){if(disposing)ResetSurface();base.Dispose(disposing);}
    }
    static class Art {
        public static GraphicsPath Round(RectangleF r,float a){GraphicsPath p=new GraphicsPath();float d=Math.Min(a*2,Math.Min(r.Width,r.Height));p.AddArc(r.X,r.Y,d,d,180,90);p.AddArc(r.Right-d,r.Y,d,d,270,90);p.AddArc(r.Right-d,r.Bottom-d,d,d,0,90);p.AddArc(r.X,r.Bottom-d,d,d,90,90);p.CloseFigure();return p;}
        public static void Fill(Graphics g,RectangleF r,float radius,Color c){using(GraphicsPath p=Round(r,radius))using(Brush b=new SolidBrush(c))g.FillPath(b,p);}
        public static void Text(Graphics g,string s,float size,Color color,RectangleF rect,bool bold=false){using(Font f=new Font("Microsoft YaHei UI",size,bold?FontStyle.Bold:FontStyle.Regular,GraphicsUnit.Pixel))using(Brush b=new SolidBrush(color))using(StringFormat sf=new StringFormat{Alignment=StringAlignment.Center,LineAlignment=StringAlignment.Center,Trimming=StringTrimming.EllipsisCharacter,FormatFlags=StringFormatFlags.NoWrap})g.DrawString(s,f,b,rect,sf);}
        public static Image Sprite(string name){using(Stream s=Assembly.GetExecutingAssembly().GetManifestResourceStream("pet."+name)){if(s==null)throw new FileNotFoundException(name);using(Image i=Image.FromStream(s))return new Bitmap(i);}}
    }
    // Dialogue and voice are separate from artwork. No network service or game audio extraction.
    sealed class Voice : IDisposable {
        public bool Enabled=false; object sapi; SoundPlayer player;
        static object Call(object o,string name,BindingFlags flag,params object[] args){return o.GetType().InvokeMember(name,flag,null,o,args,CultureInfo.InvariantCulture);}
        void Stop(){if(player!=null){player.Stop();player.Dispose();player=null;}if(sapi!=null)try{Call(sapi,"Speak",BindingFlags.InvokeMethod,"",3);}catch{}}
        public void Say(string id,string text){if(!Enabled||String.IsNullOrEmpty(text))return;Stop();try{
            string path=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"voices",id+".wav");
            if(File.Exists(path)){player=new SoundPlayer(path);player.Play();return;}
            if(sapi==null){Type t=Type.GetTypeFromProgID("SAPI.SpVoice");if(t==null)return;sapi=Activator.CreateInstance(t);}
            bool chinese=false;foreach(char c in text)if(c>=0x3400&&c<=0x9fff){chinese=true;break;}
            try{object voices=Call(sapi,"GetVoices",BindingFlags.InvokeMethod,chinese?"Language=804":"Language=409","");if(Convert.ToInt32(Call(voices,"Count",BindingFlags.GetProperty))>0){object tok=Call(voices,"Item",BindingFlags.InvokeMethod,0);Call(sapi,"Voice",BindingFlags.SetProperty,tok);}}catch{}
            Call(sapi,"Speak",BindingFlags.InvokeMethod,text,3);
        }catch{/* optional audio must not interrupt input isolation */}}
        public void Mute(){Enabled=false;Stop();}
        public void Dispose(){Stop();if(sapi!=null){try{Marshal.FinalReleaseComObject(sapi);}catch{}sapi=null;}}
    }
    static class SpeechLines {
        public static string Grade(double score){return score>80?"high":score<80?"low":"happy";}
        public static string Result(double score,Random rng,out string voiceId){if(score>80){bool a=rng.Next(2)==0;voiceId=a?"high_1":"high_2";return a?"队友吃包不解释":"豪到你了吗小妹妹";}if(score<80){voiceId="low";return "我了我了卡了卡了";}voiceId="normal";return "Nice!";}
        public static void Bubble(Graphics g,string line,string sub,float x,float y,float width){if(String.IsNullOrEmpty(line))return;float h=String.IsNullOrEmpty(sub)?27:43;
            Art.Fill(g,new RectangleF(x,y,width,h),9,Color.FromArgb(230,247,244,248));
            using(Pen p=new Pen(Color.FromArgb(190,97,85,105),1))using(GraphicsPath path=Art.Round(new RectangleF(x,y,width,h),9))g.DrawPath(p,path);
            using(Brush b=new SolidBrush(Color.FromArgb(230,247,244,248)))g.FillPolygon(b,new[]{new PointF(x+width/2-5,y+h-1),new PointF(x+width/2+5,y+h-1),new PointF(x+width/2,y+h+6)});
            Art.Text(g,line,13,Color.FromArgb(245,53,44,60),new RectangleF(x+3,y+1,width-6,25),true);
            if(!String.IsNullOrEmpty(sub))Art.Text(g,sub,10,Color.FromArgb(230,95,83,100),new RectangleF(x+3,y+24,width-6,17));}
    }
    // User-supplied Luna dialogue; text only, separate from result audio.
    static class PetDialogue {
        public static readonly string[] Actions={"sleep","scout","bow","happy","run","track","downed"};
        static readonly Dictionary<string,string[]> lines=new Dictionary<string,string[]> {
            {"bow",new[]{"我的箭下没有秘密。","I'm watching~"}},
            {"scout",new[]{"越安静的人，得到的信息越多。","在战场上，每一个微小的情报，都比子弹更有杀伤力。","多数人都只能注意到他们想注意的东西。","where are you going?"}},
            {"happy",new[]{"打你跟打靶一样简单。"}},
            {"track",new[]{"不要挣扎了，纯属浪费时间。","各方面看下来你都不行"}},
            {"downed",new[]{"为什么……我只是想知道答案","我只是想要个结果"}}
        };
        public static string[] Lines(string state){string[] values;return lines.TryGetValue(state,out values)?values:new string[0];}
        public static string[] Wrap(string text){
            if(String.IsNullOrEmpty(text))return new string[0];
            List<string> parts=new List<string>();int start=0;
            while(start<text.Length){int n=Math.Min(16,text.Length-start);
                if(start+n<text.Length&&"，。！？；：、…".IndexOf(text[start+n])>=0&&n>1)n--;
                // Prefer English word boundaries; retain the original whitespace.
                if(start+n<text.Length&&Char.IsLetter(text[start+n-1])&&text[start+n-1]<128&&Char.IsLetter(text[start+n])&&text[start+n]<128){int space=text.LastIndexOf(' ',start+n-1,n);if(space>=start)n=space-start+1;}
                parts.Add(text.Substring(start,n));start+=n;
            }return parts.ToArray();
        }
        public static int Seconds(string text,int minimum){return Math.Max(minimum,Math.Min(10,3+(int)Math.Ceiling(text.Length/5.0)));}
        public static float Height(string[] parts){return 9+18*parts.Length;}
        public static void Bubble(Graphics g,string[] parts,float x,float y,float width){if(parts.Length==0)return;float h=Height(parts);
            Art.Fill(g,new RectangleF(x,y,width,h),9,Color.FromArgb(230,247,244,248));
            using(Pen p=new Pen(Color.FromArgb(190,97,85,105),1))using(GraphicsPath path=Art.Round(new RectangleF(x,y,width,h),9))g.DrawPath(p,path);
            using(Brush b=new SolidBrush(Color.FromArgb(230,247,244,248)))g.FillPolygon(b,new[]{new PointF(x+width/2-5,y+h-1),new PointF(x+width/2+5,y+h-1),new PointF(x+width/2,y+h+6)});
            for(int i=0;i<parts.Length;i++)Art.Text(g,parts[i],13,Color.FromArgb(245,53,44,60),new RectangleF(x+5,y+4+i*18,width-10,18),true);
        }
    }
    sealed class Pet : LayerForm {
        readonly Timer timer=new Timer();readonly Random rng=new Random();readonly Dictionary<string,Image> images=new Dictionary<string,Image>();readonly Stopwatch clock=Stopwatch.StartNew();readonly Voice voice;
        string state="idle",line="",sub="";double stateEnd=0,bubbleEnd=0,next=3;readonly List<string> autoBag=new List<string>();readonly Dictionary<string,int> nextLine=new Dictionary<string,int>();string lastAuto="";bool dragging=false,moved=false,quiet=false,dailyBubble=false;Point anchor,original;int size=88;
        public event Action<Point> MenuRequested;
        public Pet(Voice v):base(true){voice=v;foreach(string k in new[]{"idle","happy","sleep","run","scout","bow","track","high","low"})images[k]=Art.Sprite(k);Size=new Size(236,184);ResetPosition();timer.Interval=83;timer.Tick+=delegate{Tick();};MouseDown+=Down;MouseMove+=MovePet;MouseUp+=Up;}
        public void Open(){if(!Visible){Render();Show();Render();timer.Start();}}
        public void CloseView(){timer.Stop();Hide();}
        public void Quiet(bool q){quiet=q;state="idle";line=sub="";stateEnd=bubbleEnd=0;next=clock.Elapsed.TotalSeconds+2;if(Visible)Render();}
        public void SetSize(int px){size=px;if(Visible)Render();}
        public void ResetPosition(){Rectangle r=Screen.FromPoint(Cursor.Position).WorkingArea;Location=new Point(r.Right-Width-6,r.Bottom-Height-3);if(Visible)Render();}
        public void React(string key,string text,string detail,int secs,string audioId,bool speak,bool daily=false){state=key;line=text;sub=detail;dailyBubble=daily;double t=clock.Elapsed.TotalSeconds;stateEnd=t+secs;bubbleEnd=t+(daily?secs:Math.Min(secs,5));next=stateEnd+3+rng.Next(4);if(speak)voice.Say(audioId,text);if(Visible)Render();}
        public void ReactDaily(string key,int minimum){string[] choices=PetDialogue.Lines(key);string text="";
            if(choices.Length>0){int i;if(!nextLine.TryGetValue(key,out i))i=rng.Next(choices.Length);text=choices[i];nextLine[key]=(i+1)%choices.Length;}
            React(key,text,"",PetDialogue.Seconds(text,minimum),"",false,true);
        }
        // Shuffle bag: each of the seven ordinary actions appears once per cycle.
        string NextAuto(){if(autoBag.Count==0){autoBag.AddRange(PetDialogue.Actions);for(int i=autoBag.Count-1;i>0;i--){int j=rng.Next(i+1);string tmp=autoBag[i];autoBag[i]=autoBag[j];autoBag[j]=tmp;}if(autoBag[0]==lastAuto){string tmp=autoBag[0];autoBag[0]=autoBag[1];autoBag[1]=tmp;}}string k=autoBag[0];autoBag.RemoveAt(0);lastAuto=k;return k;}
        void Tick(){if(!Visible||dragging)return;double t=clock.Elapsed.TotalSeconds;
            if(stateEnd>0&&t>=stateEnd){state="idle";line=sub="";stateEnd=bubbleEnd=0;}
            if(!quiet&&stateEnd==0&&t>=next){string k=NextAuto();
                ReactDaily(k,k=="sleep"?6:k=="run"?3:4);
            }if(bubbleEnd>0&&t>=bubbleEnd){line=sub="";bubbleEnd=0;}Render();}
        void Render(){double t=clock.Elapsed.TotalSeconds;PaintLayer(0,delegate(Graphics g){float bob=quiet?0:state=="sleep"?(float)(.8*Math.Sin(t*2)):state=="run"?(float)(-2+2*Math.Sin(t*14)):(float)(1.2*Math.Sin(t*3));float x=(Width-size)/2f,y=Height-size-2+bob;
            if(state=="run"&&!quiet)x+=(float)(8*Math.Sin(t*3));g.DrawImage(images[state=="downed"?"idle":state],new RectangleF(x,y,size,size));
            if(line.Length>0){if(dailyBubble){string[] parts=PetDialogue.Wrap(line);PetDialogue.Bubble(g,parts,4,y-PetDialogue.Height(parts)-7,Width-8);}else SpeechLines.Bubble(g,line,sub,4,y-((sub.Length>0)?50:34),Width-8);}
        });}
        void Down(object sender,MouseEventArgs e){if(e.Button==MouseButtons.Right){if(MenuRequested!=null)MenuRequested(Cursor.Position);return;}if(e.Button!=MouseButtons.Left)return;dragging=true;moved=false;anchor=Cursor.Position;original=Location;Capture=true;}
        void MovePet(object sender,MouseEventArgs e){if(!dragging)return;Point p=Cursor.Position;int dx=p.X-anchor.X,dy=p.Y-anchor.Y;if(Math.Abs(dx)+Math.Abs(dy)>4)moved=true;if(moved){Rectangle r=Screen.FromPoint(p).WorkingArea;Location=new Point(Math.Max(r.Left-Width/2+size/2,Math.Min(r.Right-Width/2-size/2,original.X+dx)),Math.Max(r.Top,Math.Min(r.Bottom-Height,original.Y+dy)));Render();}}
        void Up(object sender,MouseEventArgs e){if(e.Button!=MouseButtons.Left||!dragging)return;dragging=false;Capture=false;if(!moved){string[] keys={"bow","scout","happy","track"};ReactDaily(keys[rng.Next(keys.Length)],4);}}
        protected override void OnMouseCaptureChanged(EventArgs e){if(!Capture)dragging=false;base.OnMouseCaptureChanged(e);}
        protected override void Dispose(bool disposing){if(disposing){timer.Dispose();foreach(Image i in images.Values)i.Dispose();}base.Dispose(disposing);}
    }
    enum TaskKind { Gridshot, Sixshot, Microshot, SmoothTrack, ReactiveTrack, TargetSwitch, Reflex }
    sealed class TaskSpec {
        public readonly TaskKind Kind;public readonly string Title,Label;public readonly int Count;
        public readonly float RadiusScale;public readonly double Goal,MinLife,MaxLife;
        public bool Tracking{get{return Kind==TaskKind.SmoothTrack||Kind==TaskKind.ReactiveTrack||Kind==TaskKind.TargetSwitch;}}
        public bool Moving{get{return Tracking;}}
        public TaskSpec(TaskKind k,string title,string label,int n,float radius,double goal,double minLife,double maxLife){Kind=k;Title=title;Label=label;Count=n;RadiusScale=radius;Goal=goal;MinLife=minLife;MaxLife=maxLife;}
        public static readonly TaskSpec[] All={
            new TaskSpec(TaskKind.Gridshot,"Gridshot · 三目标甩枪","Gridshot",3,1,95,1.8,2.4),
            new TaskSpec(TaskKind.Sixshot,"Sixshot · 六小靶精准","Sixshot",6,.76f,78,2.8,3.6),
            new TaskSpec(TaskKind.Microshot,"Microshot · 准星微调","Microshot",1,.85f,100,1.5,2.0),
            new TaskSpec(TaskKind.SmoothTrack,"Smooth Track · 平滑跟枪","Smooth Track",1,1.25f,0,8,10),
            new TaskSpec(TaskKind.ReactiveTrack,"Reactive Track · 反应跟枪","Reactive Track",1,1.15f,0,8,10),
            new TaskSpec(TaskKind.TargetSwitch,"Target Switch · 移动目标切换","Target Switch",3,1.10f,48,4.5,6),
            new TaskSpec(TaskKind.Reflex,"Reflex · 限时反应","Reflex",1,.92f,55,1.1,1.5)
        };
        // Active monitor only, but a broad arena. Reserve the top strip for the countdown.
        public static RectangleF ArenaFor(Rectangle monitor,Rectangle desktop){
            float x=monitor.Left-desktop.Left,y=monitor.Top-desktop.Top;
            float mx=monitor.Width*.04f,my=monitor.Height*.04f;
            float top=Math.Max(82,my);
            return new RectangleF(x+mx,y+top,monitor.Width-2*mx,monitor.Height-top-my);
        }
        public static string Countdown(double remaining){int tenths=(int)Math.Ceiling(Math.Max(0,remaining)*10-1e-7);return (tenths/600).ToString("00")+":"+((tenths/10)%60).ToString("00")+"."+(tenths%10);}
    }
    // Local 2D practice profiles; values are not exported Aimlabs scenario parameters.
    static class MotionProfile {
        public const double Easy=.70, Normal=1.0, Challenge=1.35;
        public static double DisplayScale(RectangleF area){return Math.Max(.55,Math.Min(1.25,area.Height/955.0));}
        public static double SpeedFactor(RectangleF area,double setting){return DisplayScale(area)*setting;}
        public static double MaxSpeed(TaskKind kind){return kind==TaskKind.SmoothTrack?130:kind==TaskKind.ReactiveTrack?170:kind==TaskKind.TargetSwitch?125:0;}
        public static double MinSpeed(TaskKind kind){return kind==TaskKind.SmoothTrack?100:kind==TaskKind.ReactiveTrack?115:kind==TaskKind.TargetSwitch?85:0;}
        public static double MinChange(TaskKind kind){return kind==TaskKind.ReactiveTrack?1.0:1.4;}
        public static double MaxChange(TaskKind kind){return kind==TaskKind.ReactiveTrack?1.8:2.5;}
    }
    // Independent tracking diameter, scaled with the active display's usable height.
    // Defaults at 1920x1080: 64 px smooth, 56 px reactive, 44 px switching.
    static class TargetSizeProfile {
        public const double Small=.75, Normal=1.0, Large=1.25;
        public static float Radius(TaskSpec spec,RectangleF arena,float clickRadius,double trackingScale){
            if(!spec.Tracking)return Math.Max(3,clickRadius*spec.RadiusScale);
            double diameter=spec.Kind==TaskKind.SmoothTrack?64:spec.Kind==TaskKind.ReactiveTrack?56:44;
            double scaled=diameter*.5*arena.Height/955.0*trackingScale;
            return (float)Math.Max(5,Math.Min(scaled,Math.Min(arena.Width,arena.Height)*.095));
        }
    }
    static class TargetFeedback {
        public static Color Fill(int alpha,bool aimed){return aimed?Color.FromArgb(Math.Min(230,alpha*4/5),244,160,167):Color.FromArgb(Math.Max(28,alpha*3/5),56,185,96);}
        public static Color Edge(int alpha,bool aimed){return aimed?Color.FromArgb(alpha,255,183,187):Color.FromArgb(alpha,60,213,101);}
        public static Color Ring(int alpha,bool aimed,float fraction){int a=Math.Min(245,alpha+12);return aimed?Color.FromArgb(a,255,183,187):Color.FromArgb(a,fraction<.25f?190:105,235,fraction<.25f?100:145);}
    }
    sealed class Target {
        public PointF Pos,Velocity,DesiredVelocity;public readonly double Born,Life;public double Phase,SpeedPhase,ChangeAt,Damage;
        public Target(PointF p,double t,double life){Pos=p;Born=t;Life=life;}
        public double Left(double now){return Math.Max(0,Life-(now-Born));}
        public bool Alive(double now){return now-Born+1e-7<Life;}
    }
    // Active-session time only: pausing freezes both the round clock and every target deadline.
    sealed class Session {
        public readonly TaskSpec Spec;public readonly float Radius;public readonly RectangleF Arena;public readonly int Duration;
        public readonly double LifeScale,SpeedScale,MotionFactor;
        public readonly List<Target> Targets=new List<Target>();readonly Random rng;int microSteps;
        public int Hits,Misses,Expired,TrackingShots,TrackingShotHits,Replacements;public double Time,OnTarget,ReactionSum;
        public Session(TaskSpec spec,RectangleF area,float r,int duration,int seed=-1,double lifeScale=1,double speedScale=1,double trackingSize=1){Spec=spec;Arena=area;Radius=TargetSizeProfile.Radius(spec,area,r,trackingSize);Duration=duration;LifeScale=lifeScale;SpeedScale=speedScale;MotionFactor=MotionProfile.SpeedFactor(area,speedScale);rng=seed<0?new Random():new Random(seed);for(int i=0;i<Spec.Count;i++)Targets.Add(NewTarget(null));}
        static float Dist2(PointF a,PointF b){float dx=a.X-b.X,dy=a.Y-b.Y;return dx*dx+dy*dy;}
        double Rand(double a,double b){return a+rng.NextDouble()*(b-a);}
        PointF Next(PointF? avoid){
            PointF last=PointF.Empty;
            // Microshot uses short hops around a moving anchor; every fourth replacement is a wide flick.
            bool local=Spec.Kind==TaskKind.Microshot&&avoid.HasValue&&(++microSteps%4!=0);
            for(int i=0;i<450;i++){
                if(local&&i<100){double a=Rand(0,Math.PI*2),d=Rand(Math.Max(4*Radius,45),Math.Max(8*Radius,135));last=new PointF(avoid.Value.X+(float)(d*Math.Cos(a)),avoid.Value.Y+(float)(d*Math.Sin(a)));if(last.X<Arena.Left+Radius||last.X>Arena.Right-Radius||last.Y<Arena.Top+Radius||last.Y>Arena.Bottom-Radius)continue;}
                else last=new PointF((float)Rand(Arena.Left+Radius,Arena.Right-Radius),(float)Rand(Arena.Top+Radius,Arena.Bottom-Radius));
                bool ok=!avoid.HasValue||Dist2(last,avoid.Value)>Radius*Radius*16;
                foreach(Target t in Targets)if(Dist2(t.Pos,last)<Math.Pow(2*Radius+9,2)){ok=false;break;}
                if(ok)return last;
            }return last;
        }
        Target NewTarget(PointF? avoid){Target t=new Target(Next(avoid),Time,Rand(Spec.MinLife,Spec.MaxLife)*LifeScale);t.Phase=Rand(0,Math.PI*2);t.SpeedPhase=Rand(0,Math.PI*2);
            if(Spec.Kind==TaskKind.SmoothTrack)t.Velocity=SmoothVelocity(t);else if(Spec.Moving){ChooseVelocity(t,true);}return t;}
        // Slowly changing arcs with controlled speed; never derived from mouse position.
        double SmoothTurn(double age){return .27*age+.20*Math.Sin(age*.85);}
        PointF SmoothVelocity(Target t){double age=Time-t.Born,a=t.Phase+SmoothTurn(age);double speed=(115+15*Math.Sin(age*.8+t.SpeedPhase))*MotionFactor;return new PointF((float)(Math.Cos(a)*speed),(float)(Math.Sin(a)*speed));}
        void ChooseVelocity(Target t,bool first){double a=Rand(0,Math.PI*2);
            if(Spec.Kind==TaskKind.ReactiveTrack){ // Long horizontal strafes, mostly a reversal at the next turn.
                if(rng.NextDouble()<.85){bool right=first?rng.Next(2)==0:(rng.NextDouble()<.70?t.DesiredVelocity.X<0:rng.Next(2)==0);a=(right?0:Math.PI)+Rand(-.30,.30);}}
            double speed=Rand(MotionProfile.MinSpeed(Spec.Kind),MotionProfile.MaxSpeed(Spec.Kind))*MotionFactor;
            t.DesiredVelocity=new PointF((float)(Math.Cos(a)*speed),(float)(Math.Sin(a)*speed));
            if(first)t.Velocity=t.DesiredVelocity;
            t.ChangeAt=Time+Rand(MotionProfile.MinChange(Spec.Kind),MotionProfile.MaxChange(Spec.Kind));}
        static float Clamp(float a,float l,float h){return Math.Max(l,Math.Min(h,a));}
        void Move(Target t,double dt){
            if(Spec.Kind==TaskKind.SmoothTrack)t.Velocity=SmoothVelocity(t);
            else {if(Time>=t.ChangeAt)ChooseVelocity(t,false);
                // Short acceleration/deceleration ramp avoids instant full-speed reversals.
                double blend=1-Math.Exp(-dt/.14);t.Velocity=new PointF((float)(t.Velocity.X+(t.DesiredVelocity.X-t.Velocity.X)*blend),(float)(t.Velocity.Y+(t.DesiredVelocity.Y-t.Velocity.Y)*blend));}
            float x=t.Pos.X+t.Velocity.X*(float)dt,y=t.Pos.Y+t.Velocity.Y*(float)dt;
            float vx=t.Velocity.X,vy=t.Velocity.Y;float l=Arena.Left+Radius,r=Arena.Right-Radius,top=Arena.Top+Radius,b=Arena.Bottom-Radius;
            bool bounceX=x<l||x>r,bounceY=y<top||y>b;
            if(bounceX){x=x<l?2*l-x:2*r-x;vx=-vx;}if(bounceY){y=y<top?2*top-y:2*b-y;vy=-vy;}
            if(Spec.Kind==TaskKind.SmoothTrack&&(bounceX||bounceY))t.Phase=Math.Atan2(vy,vx)-SmoothTurn(Time-t.Born);
            else if(bounceX||bounceY)t.DesiredVelocity=new PointF(bounceX?-t.DesiredVelocity.X:t.DesiredVelocity.X,bounceY?-t.DesiredVelocity.Y:t.DesiredVelocity.Y);
            t.Pos=new PointF(Clamp(x,l,r),Clamp(y,top,b));t.Velocity=new PointF(vx,vy);
        }
        public int At(PointF aim){int n=-1;float d=Radius*Radius;for(int i=0;i<Targets.Count;i++){if(!Targets[i].Alive(Time))continue;float dd=Dist2(aim,Targets[i].Pos);if(dd<=d){d=dd;n=i;}}return n;}
        void Replace(int i){PointF old=Targets[i].Pos;Targets.RemoveAt(i);Targets.Add(NewTarget(old));Replacements++;}
        public bool Fire(PointF aim){if(Time>=Duration)return false;int i=At(aim);if(Spec.Tracking){TrackingShots++;if(i>=0)TrackingShotHits++;return i>=0;}if(i<0){Misses++;return false;}Hits++;ReactionSum+=Time-Targets[i].Born;Replace(i);return true;}
        public void Advance(double seconds,PointF aim){Advance(seconds,aim,aim);}
        public void Advance(double seconds,PointF startAim,PointF endAim){if(seconds<=0||Time>=Duration)return;double remaining=Math.Min(seconds,Duration-Time),elapsed=0;while(remaining>1e-7){double dt=Math.Min(.01,remaining);remaining-=dt;elapsed+=dt;Time+=dt;
            float f=(float)Math.Min(1,elapsed/seconds);PointF aim=new PointF(startAim.X+(endAim.X-startAim.X)*f,startAim.Y+(endAim.Y-startAim.Y)*f);
            if(Spec.Moving)foreach(Target t in Targets)Move(t,dt);
            if(Spec.Tracking){int n=At(aim);if(n>=0)OnTarget+=dt;
                if(Spec.Kind==TaskKind.TargetSwitch){for(int i=0;i<Targets.Count;i++){Target t=Targets[i];t.Damage=Math.Max(0,t.Damage+(n==i?dt:-dt*.65));}if(n>=0&&Targets[n].Damage>=.34){Hits++;Replace(n);}}
            }
            // Back-to-front removal preserves unprocessed indices. Each target has its own deadline.
            for(int i=Targets.Count-1;i>=0;i--){if(!Targets[i].Alive(Time)){if(!Spec.Tracking||Spec.Kind==TaskKind.TargetSwitch)Expired++;Replace(i);}}
        }if(Duration-Time<1e-6)Time=Duration;}
        public double Accuracy{get{if(Spec.Tracking)return Uptime;int attempts=Hits+Misses+Expired;return attempts==0?0:Hits*100.0/attempts;}}
        public double Uptime{get{return Time<=0?0:Math.Min(100,100*OnTarget/Time);}}
        public double PerMinute{get{return Time<=0?0:Hits*60/Time;}}
        public double Score{get{double s;if(Spec.Kind==TaskKind.SmoothTrack||Spec.Kind==TaskKind.ReactiveTrack)s=Uptime;else if(Spec.Kind==TaskKind.TargetSwitch)s=65*Math.Min(1,PerMinute/Spec.Goal)+.35*Uptime;else s=Hits==0?0:70*Math.Min(1,PerMinute/Spec.Goal)+.30*Accuracy;return Math.Round(Math.Max(0,Math.Min(100,s)),1,MidpointRounding.AwayFromZero);}}
        public string Detail{get{return Spec.Tracking?("跟枪 "+Uptime.ToString("0.0")+"%"+(Spec.Kind==TaskKind.TargetSwitch?" · 切换 "+Hits+" · 超时 "+Expired:"")):("命中 "+Hits+" · 超时 "+Expired+" · "+(Spec.Kind==TaskKind.Reflex&&Hits>0?(ReactionSum/Hits*1000).ToString("0")+"ms":Accuracy.ToString("0")+"%"));}}
    }
    sealed class Training : LayerForm {
        readonly Timer timer=new Timer();readonly Stopwatch wall=Stopwatch.StartNew();readonly Rectangle desktop,monitor;readonly Session session;readonly int targetAlpha;readonly Random rng=new Random();
        readonly PointF center;PointF lastAim,shotPos;bool shotHit;bool active=false,waiting=false,finished=false,dismiss=false,started=false,initializing=false,disposed=false;double readyAt,lastStep,releaseAt=-1,verifyAt,shotUntil;string reason="";Image resultImage;
        public string ResultLine{get;private set;}public string ResultVoice{get;private set;}public Session Result{get{return session;}}public bool Live{get{return active||waiting;}}public bool ResultReady{get{return waiting&&finished;}}
        public event Action<Training> Completed;public event Action<Training,bool,string> Suspended;public event Action<Training,string> Failed;
        public Training(TaskSpec spec,int radius,int duration,int alpha,double lifeScale,double speedScale,double trackingSize):base(false){desktop=SystemInformation.VirtualScreen;monitor=Screen.FromPoint(Cursor.Position).Bounds;Bounds=desktop;KeyPreview=true;Cursor=Cursors.Cross;targetAlpha=alpha;
            center=new PointF(monitor.Left-desktop.Left+monitor.Width/2f,monitor.Top-desktop.Top+monitor.Height/2f);lastAim=center;
            RectangleF arena=TaskSpec.ArenaFor(monitor,desktop);if(arena.Width<160||arena.Height<160)throw new InvalidOperationException("当前屏幕过小，无法安全启动训练。");session=new Session(spec,arena,radius,duration,-1,lifeScale,speedScale,trackingSize);
            timer.Interval=(long)desktop.Width*desktop.Height>5000000?33:16;timer.Tick+=delegate{Guard(Tick);};}
        void Guard(Action a){if(disposed)return;try{a();}catch(Exception ex){active=waiting=false;timer.Stop();ReleaseInput();Hide();if(Failed!=null)Failed(this,ex.Message);}}
        public void Begin(){Guard(delegate{if(active||waiting||finished)return;initializing=true;try{if(desktop!=SystemInformation.VirtualScreen||Bounds!=desktop)throw new InvalidOperationException("屏幕范围已变化，请重新创建训练。");Render();Show();Activate();Native.SetForegroundWindow(Handle);Render();VerifyCoverage();if(Native.GetForegroundWindow()!=Handle)throw new InvalidOperationException("训练窗口未获得焦点，未开始输入拦截。");
            readyAt=wall.Elapsed.TotalSeconds+2;lastStep=readyAt;verifyAt=readyAt;releaseAt=-1;started=false;shotUntil=0;lastAim=CurrentAim();active=true;waiting=false;timer.Start();Render();}finally{initializing=false;}});}
        void VerifyCoverage(){Native.RECT r;int style=Native.GetWindowLong(Handle,-20);if(!Native.GetWindowRect(Handle,out r)||r.L!=desktop.Left||r.T!=desktop.Top||r.R!=desktop.Right||r.B!=desktop.Bottom||(style&Native.WS_EX_LAYERED)==0||(style&0x20)!=0)throw new InvalidOperationException("覆盖层没有完整覆盖桌面，已停止训练。");
            foreach(Screen s in Screen.AllScreens){Rectangle b=s.Bounds;Point[] p={new Point(b.Left+4,b.Top+4),new Point(b.Right-5,b.Top+4),new Point(b.Left+4,b.Bottom-5),new Point(b.Right-5,b.Bottom-5),new Point(b.Left+b.Width/2,b.Top+b.Height/2)};foreach(Point q in p)if(Native.WindowFromPoint(new Native.POINT(q.X,q.Y))!=Handle)throw new InvalidOperationException("有其他窗口位于输入遮罩上方，已停止训练，避免误触。");}}
        void ReleaseInput(){shotUntil=0;}
        PointF CurrentAim(){Point p=Cursor.Position;return new PointF(p.X-desktop.X,p.Y-desktop.Y);}
        void Step(){if(!active||!started||waiting)return;double now=wall.Elapsed.TotalSeconds;double dt=Math.Max(0,now-lastStep);lastStep=now;PointF current=CurrentAim();session.Advance(dt,lastAim,current);lastAim=current;if(session.Time>=session.Duration)Finish();}
        void Finish(){if(!active||waiting)return;active=false;started=false;waiting=true;finished=true;dismiss=false;releaseAt=-1;ReleaseInput();resultImage=Art.Sprite(SpeechLines.Grade(session.Score));string id;ResultLine=SpeechLines.Result(session.Score,rng,out id);ResultVoice=id;Render();if(Completed!=null)Completed(this);}
        public void RequestPause(string why){Guard(delegate{if(waiting){if(finished){dismiss=true;releaseAt=-1;}return;}if(!active)return;Step();if(waiting)return;active=false;started=false;waiting=true;finished=false;dismiss=true;reason=why;releaseAt=-1;ReleaseInput();Render();});}
        void EndPending(){waiting=false;timer.Stop();ReleaseInput();Hide();if(Suspended!=null)Suspended(this,finished,reason);}
        void Tick(){double now=wall.Elapsed.TotalSeconds;if(waiting){if(finished&&!dismiss){if(Native.GetForegroundWindow()!=Handle)dismiss=true;else return;}if(Native.MouseHeld())releaseAt=-1;else if(releaseAt<0)releaseAt=now;else if(now-releaseAt>=.15)EndPending();return;}if(!active)return;
            if(desktop!=SystemInformation.VirtualScreen||Native.GetForegroundWindow()!=Handle){RequestPause("焦点或屏幕布局改变，已暂停");return;}
            if(now>=verifyAt){VerifyCoverage();verifyAt=now+.6;}
            if(!started&&now>=readyAt&&!Native.MouseHeld()){started=true;lastStep=now;lastAim=CurrentAim();}
            if(started){Step();if(!active)return;}
            Render();}
        void OnShot(PointF click){if(!active||!started||waiting||Native.GetForegroundWindow()!=Handle)return;Step();if(!active)return;shotPos=click;shotHit=session.Fire(shotPos);shotUntil=wall.Elapsed.TotalSeconds+.10;}
        protected override void OnMouseDown(MouseEventArgs e){base.OnMouseDown(e);if(e.Button==MouseButtons.Left)Guard(delegate{OnShot(new PointF(e.X,e.Y));});}
        protected override void OnDeactivate(EventArgs e){base.OnDeactivate(e);if(!initializing&&!disposed&&(active||(waiting&&finished&&!dismiss)))RequestPause("失去焦点，已暂停");}
        protected override bool ProcessCmdKey(ref Message msg,Keys k){if(k==Keys.Escape){RequestPause("已暂停");return true;}return base.ProcessCmdKey(ref msg,k);}
        string Meter(){return session.Spec.Tracking?"跟枪 "+session.Uptime.ToString("0")+"%"+(session.Spec.Kind==TaskKind.TargetSwitch?" · 切换 "+session.Hits+" · 超时 "+session.Expired:""):"命中 "+session.Hits+" · 超时 "+session.Expired+" · "+session.Accuracy.ToString("0")+"%";}
        void Render(){PaintLayer(2,delegate(Graphics g){float cx=center.X,top=monitor.Top-desktop.Top+8;double remaining=Math.Max(0,session.Duration-session.Time);
            string phase=waiting?(finished?"训练结束 · Esc 返回":"已暂停 · 松开鼠标"):!active?"准备":!started?(wall.Elapsed.TotalSeconds>=readyAt?"松开鼠标开始":"准备 "+Math.Ceiling(Math.Max(0,readyAt-wall.Elapsed.TotalSeconds)).ToString("0")):session.Spec.Label+" · Esc 暂停";
            float width=Math.Min(316,monitor.Width-16),left=cx-width/2;
            Art.Fill(g,new RectangleF(left,top,width,65),8,Color.FromArgb(224,30,38,34));
            Art.Text(g,TaskSpec.Countdown(remaining),23,Color.FromArgb(255,236,249,238),new RectangleF(left,top+1,width,27),true);
            Art.Text(g,phase,12,Color.FromArgb(245,215,230,219),new RectangleF(left,top+28,width,15));
            Art.Text(g,waiting&&finished?"得分 "+session.Score.ToString("0.0")+" / 100":session.Score.ToString("0.0")+" 分 · "+Meter(),11,Color.FromArgb(245,240,246,241),new RectangleF(left,top+43,width,15));
            using(Brush bg=new SolidBrush(Color.FromArgb(105,175,190,180)))g.FillRectangle(bg,left+8,top+60,width-16,2);
            using(Brush fg=new SolidBrush(Color.FromArgb(240,107,218,139)))g.FillRectangle(fg,left+8,top+60,(float)((width-16)*remaining/session.Duration),2);
            if(waiting){if(finished&&resultImage!=null){float bx=monitor.Right-desktop.Left-248,by=monitor.Bottom-desktop.Top-175;g.DrawImage(resultImage,new RectangleF(bx+67,by+50,108,108));SpeechLines.Bubble(g,ResultLine,session.Score.ToString("0.0")+" 分 · "+session.Detail,bx,by,240);}return;}
            if(!active||!started)return;
            int hitIndex=session.At(CurrentAim());foreach(Target t in session.Targets){PointF p=t.Pos;float r=session.Radius;RectangleF box=new RectangleF(p.X-r,p.Y-r,r*2,r*2);bool aimed=session.Spec.Tracking&&hitIndex>=0&&session.Targets[hitIndex]==t;
                using(Pen dark=new Pen(Color.FromArgb(Math.Min(110,targetAlpha),26,26,30),1.7f))g.DrawEllipse(dark,p.X-r-1,p.Y-r-1,r*2+2,r*2+2);
                using(Brush fill=new SolidBrush(TargetFeedback.Fill(targetAlpha,aimed)))g.FillEllipse(fill,box);
                using(Pen edge=new Pen(TargetFeedback.Edge(targetAlpha,aimed),1.35f))g.DrawEllipse(edge,box);
                // Lifetime ring is pink while aimed, green while off target, yellow-green near expiry.
                float fraction=(float)Math.Min(1,t.Left(session.Time)/t.Life);
                using(Pen life=new Pen(TargetFeedback.Ring(targetAlpha,aimed,fraction),1.5f))g.DrawArc(life,p.X-r-2,p.Y-r-2,2*r+4,2*r+4,-90,360*fraction);
                if(session.Spec.Kind==TaskKind.TargetSwitch&&t.Damage>0)using(Pen p2=new Pen(Color.FromArgb(Math.Min(205,targetAlpha+55),188,184,111),1.6f))g.DrawArc(p2,p.X-r-5,p.Y-r-5,2*r+10,2*r+10,-90,(float)Math.Min(360,t.Damage/.34*360));
            }
            if(wall.Elapsed.TotalSeconds<shotUntil){using(Pen p=new Pen(Color.FromArgb(160,shotHit?122:175,shotHit?220:175,shotHit?117:175),1f))g.DrawEllipse(p,shotPos.X-5,shotPos.Y-5,10,10);}

        });}
        protected override void Dispose(bool disposing){if(disposing&&!disposed){disposed=true;timer.Stop();timer.Dispose();ReleaseInput();if(resultImage!=null){resultImage.Dispose();resultImage=null;}}base.Dispose(disposing);}
    }
    sealed class Hotkeys:NativeWindow,IDisposable{
        public event Action<int> Press;public readonly List<int> Missing=new List<int>();
        public Hotkeys(){CreateHandle(new CreateParams());for(int i=1;i<=3;i++)if(!Native.RegisterHotKey(Handle,i,0x4003,((uint)Keys.F8+(uint)(i-1))))Missing.Add(i);}
        protected override void WndProc(ref Message m){if(m.Msg==0x0312&&Press!=null){Press(m.WParam.ToInt32());return;}base.WndProc(ref m);}
        public void Dispose(){for(int i=1;i<=3;i++)Native.UnregisterHotKey(Handle,i);DestroyHandle();}
    }
    sealed class App:ApplicationContext{
        readonly Pet pet;readonly Voice voice=new Voice();readonly Hotkeys hot;readonly NotifyIcon tray;readonly Icon trayIcon;readonly ContextMenuStrip menu;readonly ToolStripMenuItem toggle,play,stop,quietItem,voiceItem,taskItem;readonly List<ToolStripMenuItem> settings=new List<ToolStripMenuItem>();
        Training game;bool quiet=false,wasVisible=true,exiting=false,abort=false;int task=0,radius=12,duration=60,alpha=215;double lifeScale=1,speedScale=MotionProfile.Normal,trackingSize=TargetSizeProfile.Normal;readonly double[] best=new double[TaskSpec.All.Length];
        public App(){pet=new Pet(voice);hot=new Hotkeys();hot.Press+=OnHot;menu=new ContextMenuStrip();toggle=Item("隐藏桌宠  Ctrl+Alt+F8",TogglePet);play=Item("开始训练  Ctrl+Alt+F9",ToggleGame);stop=Item("取消训练  Ctrl+Alt+F10",StopGame);menu.Items.Add(new ToolStripSeparator());
            taskItem=Group("训练项目");for(int i=0;i<TaskSpec.All.Length;i++){int j=i;Option(taskItem,TaskSpec.All[i].Title,delegate{task=j;},delegate{return task==j;});}settings.Add(taskItem);
            ToolStripMenuItem times=Group("单局时长");foreach(int n in new[]{30,45,60,90}){int v=n;Option(times,v+" 秒"+(v==60?" · 默认":""),delegate{duration=v;},delegate{return duration==v;});}settings.Add(times);
            ToolStripMenuItem sizes=Group("点击靶点直径（基准）");foreach(int n in new[]{6,8,10,12,14,16,20}){int v=n;Option(sizes,(2*v)+" px"+(v==12?" · 默认":""),delegate{radius=v;},delegate{return radius==v;});}settings.Add(sizes);
            ToolStripMenuItem trackSizes=Group("跟枪靶点大小");foreach(double n in new[]{TargetSizeProfile.Small,TargetSizeProfile.Normal,TargetSizeProfile.Large}){double v=n;Option(trackSizes,v<1?"精准 · 75%":v>1?"宽松 · 125%":"基础 · 100%（默认）",delegate{trackingSize=v;},delegate{return trackingSize==v;});}settings.Add(trackSizes);
            ToolStripMenuItem opacity=Group("靶点可见度");foreach(int n in new[]{125,180,215,245}){int v=n;Option(opacity,Math.Round(v/255.0*100)+"% 不透明度",delegate{alpha=v;},delegate{return alpha==v;});}settings.Add(opacity);
            ToolStripMenuItem deadlines=Group("靶点时限");foreach(double n in new[]{.75,1.0,1.5}){double v=n;Option(deadlines,v==1?"标准（默认）":v<1?"挑战 · 75%":"宽松 · 150%",delegate{lifeScale=v;},delegate{return lifeScale==v;});}settings.Add(deadlines);
            ToolStripMenuItem speeds=Group("跟枪速度");foreach(double n in new[]{MotionProfile.Easy,MotionProfile.Normal,MotionProfile.Challenge}){double v=n;Option(speeds,v<1?"轻松 · 70%":v>1?"进阶 · 135%":"基础 · 100%（默认）",delegate{speedScale=v;},delegate{return speedScale==v;});}settings.Add(speeds);
            ToolStripMenuItem petSize=Group("桌宠大小");foreach(int n in new[]{64,88,112}){int v=n;petSize.DropDownItems.Add(new ToolStripMenuItem(v+" px",null,delegate{pet.SetSize(v);}));}
            ToolStripMenuItem states=Group("露娜动作预览");DailyState(states,"待机","idle");DailyState(states,"点击互动","happy");DailyState(states,"打盹","sleep");DailyState(states,"小跑","run");DailyState(states,"侦察","scout");DailyState(states,"射箭","bow");DailyState(states,"跟枪","track");DailyState(states,"受挫 · 原台词","downed");State(states,"六头 + AW · 高分","high","队友吃包不解释","high_1");State(states,"六头 + AW · 豪到你了吗","high","豪到你了吗小妹妹","high_2");State(states,"阿萨拉钢盔 + 野牛 · 低分","low","我了我了卡了卡了","low");settings.Add(states);
            quietItem=Item("安静待机（无随机动作）",delegate{quiet=!quiet;pet.Quiet(quiet);quietItem.Checked=quiet;});voiceItem=Item("训练结算语音（默认关闭）",delegate{if(voice.Enabled)voice.Mute();else voice.Enabled=true;voiceItem.Checked=voice.Enabled;});Item("重置桌宠位置",pet.ResetPosition);menu.Items.Add(new ToolStripSeparator());Item("本次最佳得分",delegate{if(game==null){pet.React("happy",TaskSpec.All[task].Label,best[task].ToString("0.0")+" / 100 · 本次运行",5,"",false);pet.Open();}});Item("退出 LunaDeskPet",ExitThread);
            trayIcon=Icon.ExtractAssociatedIcon(Application.ExecutablePath);tray=new NotifyIcon{Text="LunaDeskPet v0.2.4 · 露娜桌宠",Icon=trayIcon??SystemIcons.Application,ContextMenuStrip=menu,Visible=true};tray.DoubleClick+=delegate{TogglePet();};menu.Opening+=delegate{RefreshMenu();};pet.MenuRequested+=delegate(Point p){if(game==null||!game.Live){RefreshMenu();menu.Show(p);}};pet.Open();if(hot.Missing.Count>0)tray.ShowBalloonTip(4000,"部分快捷键不可用","可通过托盘菜单和 Esc 操作训练。",ToolTipIcon.Warning);}
        ToolStripMenuItem Item(string name,Action a){ToolStripMenuItem i=new ToolStripMenuItem(name,null,delegate{a();});menu.Items.Add(i);return i;}
        ToolStripMenuItem Group(string name){ToolStripMenuItem i=new ToolStripMenuItem(name);menu.Items.Add(i);return i;}
        void Option(ToolStripMenuItem group,string name,Action a,Func<bool> check){ToolStripMenuItem i=new ToolStripMenuItem(name,null,delegate{a();});group.DropDownItems.Add(i);group.DropDownOpening+=delegate{i.Checked=check();};}
        void DailyState(ToolStripMenuItem g,string title,string key){g.DropDownItems.Add(new ToolStripMenuItem(title,null,delegate{if(game==null){pet.ReactDaily(key,6);pet.Open();}}));}
        void State(ToolStripMenuItem g,string title,string key,string msg,string audio){g.DropDownItems.Add(new ToolStripMenuItem(title,null,delegate{if(game==null){pet.React(key,msg,"",8,audio,true);pet.Open();}}));}
        void RefreshMenu(){toggle.Text=(pet.Visible?"隐藏":"显示")+"桌宠  Ctrl+Alt+F8";play.Text=(game==null?"开始训练":game.ResultReady?"返回桌面":game.Live?"暂停训练":"继续训练")+"  Ctrl+Alt+F9";stop.Enabled=game!=null;foreach(ToolStripMenuItem i in settings)i.Enabled=game==null;quietItem.Checked=quiet;voiceItem.Checked=voice.Enabled;}
        void OnHot(int i){if(i==1)TogglePet();else if(i==2)ToggleGame();else if(i==3)StopGame();}
        void TogglePet(){if(game!=null&&game.Live){wasVisible=!wasVisible;return;}if(pet.Visible)pet.CloseView();else pet.Open();}
        void ToggleGame(){if(game!=null&&game.Live){game.RequestPause("已暂停");return;}try{wasVisible=pet.Visible;pet.CloseView();abort=false;if(game==null){game=new Training(TaskSpec.All[task],radius,duration,alpha,lifeScale,speedScale,trackingSize);game.Completed+=Completed;game.Suspended+=Suspended;game.Failed+=Failed;}game.Begin();}catch(Exception ex){if(game!=null){game.Dispose();game=null;}if(wasVisible)pet.Open();MessageBox.Show("训练未启动："+ex.Message,"LunaDeskPet",MessageBoxButtons.OK,MessageBoxIcon.Warning);}}
        void Completed(Training t){best[task]=Math.Max(best[task],t.Result.Score);voice.Say(t.ResultVoice,t.ResultLine);}
        void StopGame(){if(game==null)return;if(game.Live){abort=!game.ResultReady;game.RequestPause("已取消");}else{game.Dispose();game=null;abort=false;}}
        void Suspended(Training t,bool finished,string why){if(exiting)return;if(finished||abort){game=null;abort=false;if(finished){pet.React(SpeechLines.Grade(t.Result.Score),t.ResultLine,t.Result.Score.ToString("0.0")+" 分 · "+t.Result.Detail,10,t.ResultVoice,false);}t.Dispose();}if(wasVisible)pet.Open();}
        void Failed(Training t,string why){if(game==t){game=null;t.Dispose();}abort=false;if(wasVisible)pet.Open();MessageBox.Show("训练已停止："+why,"LunaDeskPet",MessageBoxButtons.OK,MessageBoxIcon.Warning);}
        void CloseResources(){if(exiting)return;exiting=true;if(game!=null){game.Dispose();game=null;}pet.Dispose();voice.Dispose();hot.Dispose();tray.Visible=false;tray.Dispose();if(trayIcon!=null)trayIcon.Dispose();menu.Dispose();}
        protected override void ExitThreadCore(){CloseResources();base.ExitThreadCore();}
        protected override void Dispose(bool disposing){if(disposing)CloseResources();base.Dispose(disposing);}
    }
    static class Program {
        static void Check(bool v,string s){if(!v)throw new Exception(s);}
        static void SelfTest(){RectangleF a=new RectangleF(0,0,700,400);PointF outside=new PointF(-100,-100);
            foreach(TaskSpec spec in TaskSpec.All){Session s=new Session(spec,a,12,60,17);Check(s.Targets.Count==spec.Count,"target count "+spec.Label);Check(s.Score==0,"initial score");
                if(!spec.Tracking){PointF old=s.Targets[0].Pos;s.Advance(.5,outside);Check(s.Targets[0].Pos==old,"static target drift");Check(s.Fire(old)&&s.Hits==1,"click hit");Check(!s.Fire(outside)&&s.Misses==1,"click miss");}
                else{PointF old=s.Targets[0].Pos;s.Advance(.001,old);Check(s.OnTarget>0,"tracking WITHOUT button");Check(s.TrackingShots==0,"tracking needs no shot");Check(s.Fire(s.Targets[0].Pos)&&s.TrackingShots==1&&s.TrackingShotHits==1,"optional shot");}
                s.Advance(80,outside);Check(s.Time==60,"time limit");Check(s.Score>=0&&s.Score<=100,"score bounds");foreach(Target t in s.Targets)Check(a.Contains(t.Pos),"target bounds");}
            Session grid=new Session(TaskSpec.All[0],a,12,60,4);for(int i=0;i<100;i++){grid.Advance(.30,outside);grid.Fire(grid.Targets[0].Pos);}Check(grid.Score>80,"high score");
            Check(SpeechLines.Grade(80.1)=="high"&&SpeechLines.Grade(80)=="happy"&&SpeechLines.Grade(79.9)=="low","grade boundaries");string id;for(int i=0;i<20;i++){string line=SpeechLines.Result(90,new Random(i),out id);Check(line=="队友吃包不解释"||line=="豪到你了吗小妹妹","high dialogue");}
            Check(SpeechLines.Result(79,new Random(1),out id)=="我了我了卡了卡了"&&id=="low","low result unchanged");
            Check(SpeechLines.Result(80,new Random(1),out id)=="Nice!"&&id=="normal","normal result unchanged");
            HashSet<string> dialogue=new HashSet<string>();foreach(string action in PetDialogue.Actions)foreach(string text in PetDialogue.Lines(action)){dialogue.Add(text);string[] parts=PetDialogue.Wrap(text);Check(String.Concat(parts)==text,"dialogue wrap preserves text");foreach(string part in parts)Check(part.Length<=16,"dialogue line width");Check(PetDialogue.Height(parts)+7<=184-112-4,"dialogue fits pet at max size");Check(PetDialogue.Seconds(text,4)>=4,"dialogue display duration");}Check(dialogue.Count==11,"all eleven Luna lines");Check(dialogue.Contains("where are you going?")&&dialogue.Contains("I'm watching~")&&dialogue.Contains("各方面看下来你都不行"),"new dialogue");
            foreach(int i in new[]{0,1,2,6}){
                Session x=new Session(TaskSpec.All[i],a,12,60,17);Target old=x.Targets[0];PointF p=old.Pos;
                x.Advance(old.Life-.05,outside);Check(x.Targets.Contains(old),"target remains before deadline "+i);
                x.Advance(.08,outside);Check(!x.Targets.Contains(old)&&x.Expired>0,"independent target expires "+i);
                if(x.At(p)<0)Check(!x.Fire(p),"expired target cannot be hit "+i);
                Check(x.Targets.Count==x.Spec.Count,"replenish after timeout "+i);
                Session y=new Session(TaskSpec.All[i],a,12,60,17,1.5);Check(Math.Abs(y.Targets[0].Life-old.Life*1.5)<1e-7,"lifetime setting "+i);
            }
            foreach(int i in new[]{3,4,5}){Session x=new Session(TaskSpec.All[i],a,12,60,4),y=new Session(TaskSpec.All[i],a,12,60,4);PointF old=x.Targets[0].Pos;for(int j=0;j<20;j++){x.Advance(.01,outside);y.Advance(.01,new PointF(j*11,j*7));}Check(x.Targets[0].Pos!=old,"autonomous motion");for(int j=0;j<x.Targets.Count;j++)Check(x.Targets[j].Pos==y.Targets[j].Pos,"motion independent of cursor");Check(x.OnTarget==0&&x.Score==0,"outside aim no score");Target t=x.Targets[0];x.Advance(t.Life+.1,outside);Check(!x.Targets.Contains(t),"moving target lifetime "+i);}
            Session track=new Session(TaskSpec.All[3],a,12,60,4);for(int j=0;j<200;j++)track.Advance(.005,track.Targets[0].Pos);Check(track.Uptime>95&&track.TrackingShots==0,"continuous cursor-only tracking");
            RectangleF large=TaskSpec.ArenaFor(new Rectangle(-1920,0,1920,1080),new Rectangle(-1920,0,3840,1080));Check(large.Width>=.9*1920&&large.Height>=.85*1080&&large.Top>=82,"wide screen / HUD reserved");
            Session scatter=new Session(TaskSpec.All[0],large,12,60,42);float minX=float.MaxValue,maxX=float.MinValue,minY=float.MaxValue,maxY=float.MinValue;for(int i=0;i<120;i++){Target t=scatter.Targets[0];minX=Math.Min(minX,t.Pos.X);maxX=Math.Max(maxX,t.Pos.X);minY=Math.Min(minY,t.Pos.Y);maxY=Math.Max(maxY,t.Pos.Y);scatter.Fire(t.Pos);}Check(maxX-minX>large.Width*.8&&maxY-minY>large.Height*.8,"wide random spawn coverage");
            // Size profiles: tracking is independent of click radius, and adapts to display height.
            RectangleF hd=TaskSpec.ArenaFor(new Rectangle(0,0,2560,1440),new Rectangle(0,0,2560,1440));
            foreach(int i in new[]{3,4,5}){float expected=i==3?64:i==4?56:44;
                float d=2*TargetSizeProfile.Radius(TaskSpec.All[i],large,12,1);
                Check(Math.Abs(d-expected)<.2,"1080p tracking diameter "+i);
                Check(TargetSizeProfile.Radius(TaskSpec.All[i],large,6,1)==TargetSizeProfile.Radius(TaskSpec.All[i],large,20,1),"tracking independent of click size");
                Check(TargetSizeProfile.Radius(TaskSpec.All[i],large,12,.75)<d/2&&TargetSizeProfile.Radius(TaskSpec.All[i],large,12,1.25)>d/2,"tracking size presets");
                Check(TargetSizeProfile.Radius(TaskSpec.All[i],hd,12,1)>d/2,"tracking scales to higher resolution");
                Session sizeTest=new Session(TaskSpec.All[i],large,12,60,43,1,1,1.25);Target z=sizeTest.Targets[0];
                Check(sizeTest.At(new PointF(z.Pos.X+sizeTest.Radius*.99f,z.Pos.Y))>=0,"visible radius matches hit detection");}
            Check(TargetSizeProfile.Radius(TaskSpec.All[0],large,12,1)==12,"click size unchanged");
            // Numerical speed bound for all 3 difficulty presets, excluding replacement jumps.
            foreach(int i in new[]{3,4,5})foreach(double setting in new[]{MotionProfile.Easy,MotionProfile.Normal,MotionProfile.Challenge}){
                Session speed=new Session(TaskSpec.All[i],large,12,60,71,1,setting);double cap=MotionProfile.MaxSpeed(speed.Spec.Kind)*speed.MotionFactor;
                double moved=0;for(int j=0;j<1000;j++){Target t=speed.Targets[0];PointF p=t.Pos;speed.Advance(.01,outside);if(speed.Targets.Contains(t)){double dx=t.Pos.X-p.X,dy=t.Pos.Y-p.Y,d=Math.Sqrt(dx*dx+dy*dy);Check(d<=cap*.01+.002,"speed cap "+i+" / "+setting);moved+=d;}foreach(Target q in speed.Targets)Check(large.Contains(q.Pos),"motion boundary");}
                Check(moved>0,"nonzero movement");}
            Session tint=new Session(TaskSpec.All[3],large,12,60,8);Check(tint.At(tint.Targets[0].Pos)==0&&tint.At(outside)<0,"feedback hit test");Color green=TargetFeedback.Fill(215,false),pink=TargetFeedback.Fill(215,true);Check(green.G>green.R&&pink.R>pink.G&&pink.B>100,"green to light red fill");Check(TargetFeedback.Edge(215,true).R>TargetFeedback.Edge(215,true).G,"pink edge");Check(TargetFeedback.Ring(215,true,.9f).R>TargetFeedback.Ring(215,true,.9f).G,"pink ring");
            Check(Math.Abs(MotionProfile.SpeedFactor(large,1)-1)<.001&&MotionProfile.SpeedFactor(large,.7)<MotionProfile.SpeedFactor(large,1),"speed scale");
            Check(TaskSpec.Countdown(60)=="01:00.0"&&TaskSpec.Countdown(59.8)=="00:59.8"&&TaskSpec.Countdown(.01)=="00:00.1"&&TaskSpec.Countdown(0)=="00:00.0","countdown format");
            foreach(string k in new[]{"idle","happy","sleep","run","scout","bow","track","high","low"})using(Image i=Art.Sprite(k)){Check(i.Width==320&&i.Height==320,"sprite "+k);}}
        [STAThread]static void Main(string[] args){if(args.Length==1&&args[0]=="--self-test"){string path=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"self-test-result.txt");try{SelfTest();File.WriteAllText(path,"PASS: cursor-only tracking, independent movement and lifetime, motion speed caps (3 presets), green/pink hit feedback, independent display-scaled tracking size, wide spawn coverage, countdown, scoring, result dialogue, eleven Luna lines, sprites.");Environment.ExitCode=0;}catch(Exception ex){File.WriteAllText(path,"FAIL: "+ex.ToString());Environment.ExitCode=1;}return;}Native.Dpi();bool created;using(Mutex m=new Mutex(true,"Local\\LunaDeskPet_v02",out created)){if(!created){MessageBox.Show("已有 LunaDeskPet 在运行，请先从系统托盘退出旧版，再启动新版。","LunaDeskPet v0.2.4",MessageBoxButtons.OK,MessageBoxIcon.Information);return;}Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);Application.SetUnhandledExceptionMode(UnhandledExceptionMode.ThrowException);try{using(App app=new App())Application.Run(app);}catch(Exception ex){MessageBox.Show("程序已停止："+ex.Message,"LunaDeskPet",MessageBoxButtons.OK,MessageBoxIcon.Warning);}}}
    }
}
