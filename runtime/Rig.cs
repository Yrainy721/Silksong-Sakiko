using System;
using System.IO;
using System.Text;
using System.Collections.Generic;

namespace Sakiko.Live {
    // Character plane: +X forward, +Y down, 64 pixels to one world unit.
    // This file deliberately has no Unity dependency. The same code runs in replay.
    internal struct V {
        public float x,y;
        public V(float x,float y){this.x=x;this.y=y;}
        public static V operator +(V a,V b){return new V(a.x+b.x,a.y+b.y);}
        public static V operator -(V a,V b){return new V(a.x-b.x,a.y-b.y);}
        public static V operator *(V a,float t){return new V(a.x*t,a.y*t);}
        public static V Mix(V a,V b,float t){return new V(a.x+(b.x-a.x)*t,a.y+(b.y-a.y)*t);}
        public float Mag { get{return (float)Math.Sqrt(x*x+y*y);} }
        public float Bearing {get{return (float)Math.Atan2(y,x)*M.Deg;}}
        public static V Ray(float degrees,float length){
            double t=degrees*M.Rad;
            return new V((float)Math.Cos(t)*length,(float)Math.Sin(t)*length);
        }
        public static float Cross(V a,V b){return a.x*b.y-a.y*b.x;}
        public static V Read(BinaryReader r){return new V(r.ReadSingle(),r.ReadSingle());}
    }
    internal static class M {
        public const float Rad=.017453292519943295f, Deg=57.29577951308232f;
        public static float Mix(float a,float b,float t){return a+(b-a)*t;}
        public static float Delta(float a,float b){float d=(b-a)%360f;return d>180?d-360:(d< -180?d+360:d);}
        public static float Turn(float a,float b,float t){return a+Delta(a,b)*t;}
        public static float Clamp(float t,float a,float b){return t<a?a:t>b?b:t;}
        public static float Sat(float x){return x<=0?0:x>=1?1:x;}
        public static float Smooth(float x){x=Sat(x);return x*x*(3-2*x);}
        public static float Wave(float turns){return (float)Math.Sin(turns*6.283185307179586);}
        public static float Cos(float turns){return (float)Math.Cos(turns*6.283185307179586);}
        public static float Response(float dt,float rate){return 1f-(float)Math.Exp(-dt*rate);}
        public static float Wrap(float t){return t-(float)Math.Floor(t);}
        public static void Check(bool ok,string label){if(!ok)throw new InvalidDataException("Sakiko: "+label);}
        public static string Text(BinaryReader r){int n=r.ReadUInt16();Check(n<1024,"word");return Encoding.UTF8.GetString(r.ReadBytes(n));}
        public static float[] Array(BinaryReader r,int n){
            byte[] b=r.ReadBytes(n*4);Check(b.Length==n*4,"curve");
            float[] res=new float[n];Buffer.BlockCopy(b,0,res,0,b.Length);return res;
        }
    }
    internal struct Mat {
        public float a,b,c,d,x,y;
        public V Pos {get{return new V(x,y);}}
        public V XY(float u,float v){return new V(a*u+c*v+x,b*u+d*v+y);}
        public V XY(V q){return XY(q.x,q.y);}
        public static Mat Read(BinaryReader r){
            return new Mat{a=r.ReadSingle(),b=r.ReadSingle(),c=r.ReadSingle(),d=r.ReadSingle(),x=r.ReadSingle(),y=r.ReadSingle()};
        }
        public static Mat Blend(Mat u,Mat v,float t){
            return new Mat{a=u.a+(v.a-u.a)*t,b=u.b+(v.b-u.b)*t,c=u.c+(v.c-u.c)*t,d=u.d+(v.d-u.d)*t,x=u.x+(v.x-u.x)*t,y=u.y+(v.y-u.y)*t};
        }
        public Mat Then(Mat next){
            return new Mat{a=next.a*a+next.c*b,b=next.b*a+next.d*b,c=next.a*c+next.c*d,d=next.b*c+next.d*d,
                x=next.a*x+next.c*y+next.x,y=next.b*x+next.d*y+next.y};
        }
        public static Mat Map(V pivot,V goal,float degrees,float scale){
            V k=V.Ray(degrees,scale);
            return new Mat{a=k.x,b=k.y,c=-k.y,d=k.x,x=goal.x-k.x*pivot.x+k.y*pivot.y,y=goal.y-k.y*pivot.x-k.x*pivot.y};
        }
        public static Mat Rotate(V p,float degrees){return Map(p,p,degrees,1);}
        // Map both contact points. Length changes affect the longitudinal axis only.
        public static Mat Link(V a,V b,V x,V y){
            V ab=b-a,xy=y-x;
            float source=Math.Max(.0001f,ab.Mag),dest=Math.Max(.0001f,xy.Mag);
            V m=ab*(1f/source),n=xy*(1f/dest);
            float r=dest/source;
            Mat q=new Mat{a=n.x*r*m.x+n.y*m.y,c=n.x*r*m.y-n.y*m.x,
                          b=n.y*r*m.x-n.x*m.y,d=n.y*r*m.y+n.x*m.x};
            q.x=x.x-q.a*a.x-q.c*a.y;q.y=x.y-q.b*a.x-q.d*a.y;
            return q;
        }
    }
    internal enum Act {Rest,Walk,Run,Sprint,Turn,Brake,Dash,Air,AirDash,Double,Land,Hard,Wall,WallJump,WallRun,Crouch,Glide,Grapple,Stagger,Guard,Bind,Toss,LungePrep,Recovery,Charge,Attack,Skid,Bounce,Roll,Lift,Cast,Seat,Music,LineEnd,
                       Chart,Door,Talk,Collect,ThrowHigh,ThrowWall,Craft,Water,Collapse,Revive,
                       SilkRush,Storm,SilkBurst,Volley,Salute,CounterLesson,Ascent,Hang,Evade,
                       Struggle,Rally,Launch,Hurl,Brew,Overload,Heart,Injector,Screw,Flint,Cannon,Siphon,Web,Rod,Trap,Line,
                       Listen,Kneel,Prostrate,Votive,Journey,Caged,Uncloaked,Shrine,Phantom,House,Dice,Caught,
                       Slab,Abyss,Cradle,Voyage,Bell,Summit,Dive,ThreadCatch,
                       CrossCut,Angel,SilkCatch,Crystal,Fatal,HeartBreak,
                       RedFall,BeastMemory,Palace,Roots,Sewing,Hive,Ritual,Captive}
    internal struct Reach {
        public V axes,shift;
        public bool timed;
        public float time;
        public void Stamp(float tick){timed=true;time=tick;}
    }
    internal struct Mark {
        public V goal,dx,dy;
        public float amount;
        public V Aim(Reach gear){return goal+dx*gear.axes.x+dy*gear.axes.y+gear.shift*amount;}
    }
    internal sealed partial class Clip {
        public GuardCel[] art;
        public string name;
        public bool dagger,longNeedle,cloakless,tool,heart;
        public Crest crest;
        public CrestCurve curve;
        public WheelGuide wheel;
        public bool Extended {get{return crest>=Crest.Hunter;}}
        public bool MoonCut {get{return crest==Crest.Shaman&&(route==1||route==2);}}
        public bool BriarCut {get{return crest==Crest.Witch&&(route==1||route==2);}}
        public bool PointCut {get{return (crest==Crest.Architect||crest==Crest.Seafarer)&&
            (route==1||route==2)&&!Hooked&&!Tension;}}
        public bool ChainCut {get{return SpellPair||PointCut;}}
        public bool SpellPair {get{return MoonCut||BriarCut;}}
        public bool Feral {get{return crest==Crest.Beast||crest==Crest.Rage;}}
        public bool NewStyle {get{return Feral||crest==Crest.Shaman;}}
        // The last three banks reuse body names with a different live
        // hitbox. Expose their true family to posture, grip and fabric.
        public Crest Family {get{return crest==Crest.OldDrill||crest==Crest.PoweredDash?Crest.Architect:
            crest==Crest.OldLash?Crest.Witch:crest;}}
        public bool Expansion {get{return crest>=Crest.Architect;}}
        public bool Hooked {get{return crest==Crest.Seafarer&&name.EndsWith(" Hook",StringComparison.Ordinal);}}
        public bool Tension {get{return crest==Crest.Seafarer&&name.EndsWith(" Tear Antic",StringComparison.Ordinal);}}
        public bool Rip {get{return crest==Crest.Seafarer&&route>=18&&route<=22;}}
        public bool InWheel {get{return Feral&&(wheel!=null||name.StartsWith("SpinBall",StringComparison.Ordinal));}}
        public bool Projects {get{return Paired||Directed||curve!=null||wheel!=null;}}
        public bool DownCut {get{return route==4||route==5||route==13||route==14||route==21;}}
        public string stage;
        public int width,height;
        public Picture[] registered;
        public string collection;
        public CaptureCell[] captures;
        public Act kind;
        public int route;
        public float fps;
        public string[] names,aliases;
        public V scale,position;
        public Mark[] keys;
        public V[] depth;
        public int repeat;
        public V WaterBounds(float frame){
            int i=Math.Min((int)frame,Count-1),j=i+1;
            if(j==Count)j=repeat==255?i:repeat;
            return V.Mix(depth[i],depth[j],M.Smooth(frame-i));
        }
        public int Count {get{return names.Length;}}
        public Clip(BinaryReader r){
            name=M.Text(r);byte library=r.ReadByte();dagger=library==1;cloakless=library==2;tool=library==3;heart=library==4;
            crest=dagger||library>=6?(Crest)library:Crest.None;
            kind=(Act)r.ReadByte();route=r.ReadByte();
            M.Check(library<=16&&heart==(kind==Act.Heart)&&tool==(kind>=Act.Injector&&kind<=Act.Line)&&
                (!cloakless||kind!=Act.Attack)&&(!dagger||route<=10),"body library");
            if(Extended)M.Check(route==0?(kind==Act.LungePrep||kind==Act.Recovery||(NewStyle||Expansion)&&(kind==Act.Bind||kind==Act.Charge)):
                (kind==Act.Attack&&(route==1||route==2||route==3||route==4||route==6||route==7||route==9||
                 crest==Crest.Reaper&&(route==13||route==17)||Feral&&(route==11||route==12)||
                 Family==Crest.Architect&&(route==13||route==14||route==15)||
                 Family==Crest.Witch&&(route==8||route==13||route==16)||Rip)),"crest route");
            if(library==5){
                stage=M.Text(r);
                M.Check(route==0&&(kind>=Act.Shrine||kind==Act.Music),"stage track");
                if(stage=="SpriteRenderer"){
                    width=r.ReadUInt16();height=r.ReadUInt16();
                    M.Check(width>0&&width<2048&&height>0&&height<2048,"scene registration");
                }
            }
            int n=r.ReadByte();fps=r.ReadSingle();
            M.Check(n>0&&n<120&&fps>0&&fps<400&&route<=22&&kind<=Act.Captive,"clip");
            names=new string[n];aliases=new string[n];
            for(int i=0;i<n;i++){names[i]=M.Text(r);aliases[i]=names[i]+"#"+name;}
            if(width>0){
                registered=new Picture[n];
                for(int i=0;i<n;i++){
                    Picture pic=new Picture{clip=this,cell=i,width=width,height=height};
                    if(kind>=Act.CrossCut){
                        pic.width=r.ReadUInt16();pic.height=r.ReadUInt16();
                        pic.pin=new V(r.ReadUInt16(),r.ReadUInt16());
                        M.Check(pic.pin.x>0&&pic.pin.x<pic.width&&pic.pin.y>0&&pic.pin.y<pic.height&&
                            pic.width<2048&&pic.height<2048,"combat cell");
                    }
                    if(kind>=Act.RedFall)pic.memory=MemoryCell.Read(pic,names[i]);
                    registered[i]=pic;
                }
            }
            if(kind>=Act.SilkRush||(NewStyle||Expansion)&&kind==Act.Bind){
                repeat=r.ReadByte();
                M.Check(!dagger&&route==0&&(repeat==255||repeat<n),"skill loop");
            }
            if(kind==Act.Captive){
                M.Check(stage!=null&&width==0,"mixed clip");
                collection=M.Text(r);char id=(char)r.ReadByte();
                captures=new CaptureCell[n];
                for(int i=0;i<n;i++)captures[i]=new CaptureCell(r,id);
            }
            if(kind==Act.Water){
                repeat=r.ReadByte();
                M.Check(!dagger&&route==0&&(repeat==255||repeat<n),"water loop");
                depth=new V[n];
                for(int i=0;i<n;i++){
                    V p=V.Read(r);M.Check(p.x<p.y&&p.x> -256&&p.y<256,"water bounds");depth[i]=p;
                }
            }
            if(route!=0){
                M.Check((dagger||Extended)&&kind==Act.Attack,"crest");
                if(Paired)M.Check(n==(route==1?4:5)&&fps==25,"paired cut clock");
                if(DaggerDown)M.Check(n==7&&fps==25,"down cut clock");
                if(Directed)M.Check(n==5&&fps==(route==3?25:18),"upper or running cut clock");
                scale=V.Read(r);position=V.Read(r);longNeedle=r.ReadByte()!=0;
                if(route==11||route==12){wheel=new WheelGuide(r,n);return;}
                if(Extended){curve=new CrestCurve(r,MoonCut);return;}
                keys=new Mark[n];
                for(int i=0;i<n;i++)keys[i]=new Mark{goal=V.Read(r),amount=r.ReadSingle(),dx=V.Read(r),dy=V.Read(r)};
            }
        }
        public bool Match(int i,int n,string sprite){
            return n==Count&&i>=0&&i<n&&(String.Equals(names[i],sprite,StringComparison.OrdinalIgnoreCase)||
                String.Equals(aliases[i],sprite,StringComparison.OrdinalIgnoreCase));
        }
        static float Tangent(float a,float b){return a*b<=0f?0f:2*a*b/(a+b);}
        static float Curve(float p,float a,float b,float q,float t){
            float u=1-t;
            return a+(b-a)*t*t*(3-2*t)+t*u*(u*Tangent(a-p,b-a)-t*Tangent(b-a,q-b));
        }
        public bool Paired {get{return dagger&&(route==1||route==2);}}
        public bool DaggerDown {get{return dagger&&(route==4||route==5);}}
        public bool Directed {get{return dagger&&(route==3||route==7||route==8);}}
        public V Target(float frame,Reach gear){
            if(wheel!=null)return wheel.Rim(new V(),wheel.Degrees(frame),gear);
            if(curve!=null)return curve.Sample(this,frame,gear).point;
            if(Directed)return new DirectedCut(this,frame).Aim(gear);
            if(Paired)return new CutSweep(this,gear.timed?gear.time:frame).Aim(gear);
            if(DaggerDown)return DownArc.Point(this,frame,gear);
            int i=Math.Min((int)frame,Count-1),j=Math.Min(i+1,Count-1);
            V a=keys[i].Aim(gear);if(i==j||frame==i)return a;
            V b=keys[j].Aim(gear),p=keys[Math.Max(0,i-1)].Aim(gear),q=keys[Math.Min(Count-1,j+1)].Aim(gear);
            float f=frame-i;
            return new V(Curve(p.x,a.x,b.x,q.x,f),Curve(p.y,a.y,b.y,q.y,f));
        }
    }
    internal struct Bind {public int bone;public float x,y,w;}
    internal struct Vertex {
        public int start,count;
        public V uv;
        public float edge;
    }
    internal sealed class Layer {
        public int id,mask;
        public string name;
        public bool isMask;
        public Vertex[] points;
        public Bind[] binds;
        public V[] xy;
        public int[] triangles;
        public byte red,green,blue,alpha;
        internal Layer(int vertices,int indices){
            points=new Vertex[vertices];xy=new V[vertices];triangles=new int[indices];
        }
        public Layer(BinaryReader r,int joints,int maxLinks=8){
            id=r.ReadByte();name=M.Text(r);isMask=r.ReadByte()!=0;mask=r.ReadByte();
            int n=r.ReadUInt16(),t=r.ReadUInt16();
            M.Check(n>0&&n<400&&t%3==0&&t<2500&&id<128&&mask<128&&(!isMask||n<24),"slot");
            points=new Vertex[n];xy=new V[n];triangles=new int[t];
            red=(byte)Math.Round(255*r.ReadSingle());green=(byte)Math.Round(255*r.ReadSingle());
            blue=(byte)Math.Round(255*r.ReadSingle());alpha=(byte)Math.Round(255*r.ReadSingle());
            for(int i=0;i<t;i++){triangles[i]=r.ReadUInt16();M.Check(triangles[i]<n,"tri");}
            List<Bind> b=new List<Bind>(n*2);
            for(int i=0;i<n;i++){
                Vertex v=new Vertex{uv=V.Read(r),edge=r.ReadSingle(),start=b.Count,count=r.ReadByte()};
                M.Check(v.count>=1&&v.count<=maxLinks&&v.edge>=0&&v.edge<1.05,"source vertex");
                float w=0;
                for(int j=0;j<v.count;j++){
                    Bind z=new Bind{bone=r.ReadUInt16(),w=r.ReadSingle(),x=r.ReadSingle(),y=r.ReadSingle()};
                    M.Check(z.bone<joints&&z.w>=0,"joint");
                    b.Add(z);w+=z.w;
                }
                M.Check(Math.Abs(w-1f)<.0001f,"weight");
                points[i]=v;
            }
            binds=b.ToArray();
        }
        public Layer ForScene(){
            Layer r=(Layer)MemberwiseClone();r.xy=new V[xy.Length];return r;
        }
        public void Skin(Mat[] m,V length){
            for(int i=0;i<points.Length;i++){
                Vertex v=points[i];float x=0,y=0;
                for(int j=v.start,end=v.start+v.count;j<end;j++){
                    Bind z=binds[j];Mat a=m[z.bone];
                    x+=(a.x+a.a*z.x+a.c*z.y)*z.w;
                    y+=(a.y+a.b*z.x+a.d*z.y)*z.w;
                }
                xy[i]=new V(x+v.edge*length.x,y+v.edge*length.y);
            }
        }
    }

    // Sparse translation response of a Spine control along its own horizontal
    // axis. The channel is applied to freshly sampled source matrices, once.
    internal sealed class TurnControl {
        struct Link {public int id;public float gain,normal;}
        readonly Link[] links;
        readonly int target;
        public TurnControl(BinaryReader r,int bones,int index){
            target=index;
            int count=r.ReadUInt16(),last=-1;
            M.Check(count>0&&count<=bones,"control count");
            links=new Link[count];bool hasRoot=false;
            for(int j=0;j<count;j++){
                int id=r.ReadUInt16();
                float a=r.ReadSingle(),b=r.ReadSingle();
                M.Check(id>last&&id<bones&&Math.Abs(a)<=1.01f&&Math.Abs(b)<.02f,"control response");
                if(id==index&&a>.999f)hasRoot=true;
                links[j]=new Link{id=id,gain=a,normal=b};last=id;
            }
            M.Check(hasRoot,"control root");
        }
        public void Apply(Mat[] source,float delta){
            Mat axis=source[target];
            float x=axis.a*delta,y=axis.b*delta;
            for(int i=0;i<links.Length;i++){
                Link l=links[i];
                source[l.id].x+=x*l.gain-y*l.normal;
                source[l.id].y+=y*l.gain+x*l.normal;
            }
        }
    }
    internal sealed class Picture {
        public Clip clip;
        public int cell,width,height;
        public V pin;
        public MemoryCell memory;
    }
    internal sealed class Bank {
        public const float BodyV=1664f/2048f;
        public const int StrideWidth=17,SeatWidth=26;
        public readonly TurnControl gaze,chestTurn;
        public readonly RearRig rear;
        public readonly Dictionary<string,Clip> knight=new Dictionary<string,Clip>(StringComparer.Ordinal);
        public readonly Dictionary<string,Clip> cloakless=new Dictionary<string,Clip>(StringComparer.Ordinal);
        public readonly Dictionary<string,Clip> tools=new Dictionary<string,Clip>(StringComparer.Ordinal);
        public readonly Dictionary<string,Clip> hearts=new Dictionary<string,Clip>(StringComparer.Ordinal);
        public readonly Dictionary<string,List<Clip>> scenes=new Dictionary<string,List<Clip>>(StringComparer.Ordinal);
        public readonly HashSet<string> captureLibraries=new HashSet<string>(StringComparer.Ordinal);
        public readonly Dictionary<string,Picture> pictures=new Dictionary<string,Picture>(StringComparer.Ordinal);
        public bool SceneTrack(string name,int cell,int count,string sprite,out Clip clip){
            return SceneTrack(name,cell,count,sprite,null,out clip);
        }
        public bool SceneTrack(string name,int cell,int count,string sprite,string collection,out Clip clip){
            List<Clip> choices;
            if(scenes.TryGetValue(name,out choices)){
                for(int i=0;i<choices.Count;i++){
                    Clip candidate=choices[i];
                    if(candidate.collection!=null&&candidate.collection!=collection)continue;
                    if(candidate.Match(cell,count,sprite)){clip=candidate;return true;}
                }
            }
            clip=null;return false;
        }
        public readonly Dictionary<string,Clip> beast=new Dictionary<string,Clip>(StringComparer.Ordinal);
        public readonly Dictionary<string,Clip> rage=new Dictionary<string,Clip>(StringComparer.Ordinal);
        public readonly Dictionary<string,Clip> shaman=new Dictionary<string,Clip>(StringComparer.Ordinal);
        public readonly Dictionary<string,Clip> architect=new Dictionary<string,Clip>(StringComparer.Ordinal);
        public readonly Dictionary<string,Clip> witch=new Dictionary<string,Clip>(StringComparer.Ordinal);
        public readonly Dictionary<string,Clip> seafarer=new Dictionary<string,Clip>(StringComparer.Ordinal);
        public readonly Dictionary<string,Clip> poweredDash=new Dictionary<string,Clip>(StringComparer.Ordinal);
        public readonly Dictionary<string,Clip> oldDrill=new Dictionary<string,Clip>(StringComparer.Ordinal);
        public readonly Dictionary<string,Clip> oldLash=new Dictionary<string,Clip>(StringComparer.Ordinal);
        public Dictionary<string,Clip> Armory(Crest c){
            switch(c){
                case Crest.Architect:return architect;
                case Crest.Witch:return witch;
                case Crest.Seafarer:return seafarer;
                case Crest.PoweredDash:return poweredDash;
                case Crest.OldDrill:return oldDrill;
                case Crest.OldLash:return oldLash;
                case Crest.Beast:return beast;
                case Crest.Shaman:return shaman;
                case Crest.Rage:return rage;
                case Crest.Hunter:return hunter;
                case Crest.Reaper:return reaper;
                case Crest.Wanderer:return wanderer;
                default:throw new InvalidDataException("Unmapped weapon");
            }
        }
        public readonly Dictionary<string,Clip> hunter=new Dictionary<string,Clip>(StringComparer.Ordinal);
        public readonly Dictionary<string,Clip> reaper=new Dictionary<string,Clip>(StringComparer.Ordinal);
        public readonly Dictionary<string,Clip> wanderer=new Dictionary<string,Clip>(StringComparer.Ordinal);
        public readonly Dictionary<string,int> index=new Dictionary<string,int>(StringComparer.Ordinal);
        public string[] names;
        public int[] parent;
        public Layer[] layers=new Layer[128];
        public Layer[][] stacks=new Layer[2][];
        public Mat[][] idle;
        public byte[] blink;
        public float[] steps,attack,combat,seat;
        public int gaitFrames;
        public byte[] png;
        public readonly byte[] hud,title;
        static byte[] Art(BinaryReader reader,int w,int h){
            int count=reader.ReadInt32();M.Check(count>4096&&count<2000000,"art size");
            var b=reader.ReadBytes(count);
            M.Check(b.Length==count&&b[0]==137&&b[1]==80&&b[2]==78&&b[3]==71&&
                b[16]==0&&b[17]==0&&b[18]*256+b[19]==w&&
                b[20]==0&&b[21]==0&&b[22]*256+b[23]==h,"art dimensions");
            return b;
        }
        public V tipPoint,guardEnd,cupUV;
        public readonly Mat musicCuff;
        public readonly V gripLocal;
        public readonly float gripAxis;
        public readonly int cuffBone;
        readonly int[] tipId=new int[3];
        readonly float[] tipW=new float[3];
        public V ActualTip(){
            var p=layers[116].xy;
            return p[tipId[0]]*tipW[0]+p[tipId[1]]*tipW[1]+p[tipId[2]]*tipW[2];
        }
        public int Id(string n){return index[n];}
        public bool Under(int id,int a){while(id>=0){if(id==a)return true;id=parent[id];}return false;}
        // Do not let a stand-in overwrite the player's frozen skin vertices.
        // Reference the same atlas, keyframes, weights and read-only bindings.
        public Bank ForScene(){
            Bank b=(Bank)MemberwiseClone();
            b.layers=new Layer[layers.Length];
            for(int i=0;i<layers.Length;i++)if(layers[i]!=null)b.layers[i]=layers[i].ForScene();
            b.stacks=new Layer[stacks.Length][];
            for(int j=0;j<stacks.Length;j++){
                b.stacks[j]=new Layer[stacks[j].Length];
                for(int k=0;k<stacks[j].Length;k++)b.stacks[j][k]=b.layers[stacks[j][k].id];
            }
            return b;
        }
        public Bank(string path){
            long length=new FileInfo(path).Length;
            M.Check(length>200000&&length<12000000,"file size");
            using(var stream=new MemoryStream(File.ReadAllBytes(path),false))
            using(var r=new BinaryReader(stream)){
                M.Check(Encoding.ASCII.GetString(r.ReadBytes(8))=="SAKI0240","header");
                int n=r.ReadUInt16(),slots=r.ReadUInt16(),clips=r.ReadUInt16(),samples=r.ReadUInt16();
                gaitFrames=r.ReadUInt16();
                M.Check(n==318&&slots==104&&clips==1023&&samples==121&&gaitFrames==51,"counts");
                parent=new int[n];names=new string[n];
                for(int i=0;i<n;i++){
                    names[i]=M.Text(r);index.Add(names[i],i);
                    int q=r.ReadUInt16();parent[i]=q==65535?-1:q;M.Check(parent[i]<i,"parent");
                }
                for(int i=0;i<slots;i++){Layer a=new Layer(r,n);M.Check(layers[a.id]==null,"duplicate");layers[a.id]=a;}
                for(int i=0;i<2;i++){
                    Layer[] order=new Layer[r.ReadByte()];
                    for(int j=0;j<order.Length;j++){
                        order[j]=layers[r.ReadByte()];
                        M.Check(order[j]!=null&&order[j].id!=46&&order[j].id!=47,"order");
                    }
                    stacks[i]=order;
                }
                M.Check(layers[116].name=="C_Weapon_A"&&layers[114]==null&&layers[117]==null&&parent[Id("C_Weapon_A")]==Id("F_L_Hand"),"white sword");
                cuffBone=Id("F_R_Hand_Deco");
                foreach(int id in new int[]{0,7,8,9,10,11}){
                    Layer part=layers[id];
                    M.Check(part!=null&&part.points.Length>3&&part.points.Length==part.binds.Length,"spread hand");
                    foreach(Bind bind in part.binds)M.Check(bind.bone==Id("F_R_Hand"),"spread wrist");
                }
                for(int slot=62;slot<=67;slot++){
                    Layer palm=layers[slot];
                    M.Check(palm!=null&&palm.points.Length==palm.binds.Length&&
                        palm.name.StartsWith("F_L_",StringComparison.Ordinal),"water glove");
                    foreach(Bind bind in palm.binds)M.Check(bind.bone==Id("F_L_Hand"),"water wrist");
                }
                for(int slot=46;slot<=47;slot++){
                    Layer part=layers[slot];
                    M.Check(part!=null&&part.name==(slot==46?"F_R_Hand":"F_R_Fins")&&
                            part.points.Length==4&&part.binds.Length==4,"music hand");
                    foreach(Bind bind in part.binds)M.Check(bind.bone==Id("F_R_Hand"),"music wrist");
                }
                musicCuff=Mat.Read(r);
                Mat grip=Mat.Read(r);
                gripLocal=grip.Pos;gripAxis=new V(grip.a,grip.b).Bearing;
                M.Check(gripLocal.Mag>5&&gripLocal.Mag<20&&gripAxis>20&&gripAxis<50&&
                        musicCuff.a*musicCuff.d-musicCuff.b*musicCuff.c>.99f,"music socket");
                int root=Id("F_Tail");for(int i=1;i<9;i++)M.Check(Id("F_Tail"+(i+1))==root+i,"train order");
                for(int i=0;i<3;i++)tipId[i]=r.ReadUInt16();
                for(int i=0;i<3;i++)tipW[i]=r.ReadSingle();
                tipPoint=V.Read(r);guardEnd=V.Read(r);
                idle=new Mat[samples][];blink=new byte[samples];
                for(int i=0;i<samples;i++){
                    blink[i]=r.ReadByte();idle[i]=new Mat[n];
                    for(int j=0;j<n;j++)idle[i][j]=Mat.Read(r);
                }
                steps=M.Array(r,gaitFrames*StrideWidth);attack=M.Array(r,40*12);combat=M.Array(r,40*12);
                M.Check(r.ReadUInt16()==301&&r.ReadUInt16()==SeatWidth,"seated cycle");
                seat=M.Array(r,301*SeatWidth);
                gaze=new TurnControl(r,n,Id("F_Head_LR_A"));
                chestTurn=new TurnControl(r,n,Id("F_Chest3"));
                int sceneCount=0;
                for(int i=0;i<clips;i++){
                    Clip c=new Clip(r);
                    if(c.width>0){
                        for(int j=0;j<c.Count;j++)pictures.Add(c.names[j],c.registered[j]);
                    }else if(c.stage!=null){
                        List<Clip> choices;
                        if(!scenes.TryGetValue(c.name,out choices))scenes.Add(c.name,choices=new List<Clip>(1));
                        if(c.captures!=null)captureLibraries.Add(c.stage);
                        choices.Add(c);sceneCount++;
                    }else if(c.Extended)Armory(c.crest).Add(c.name,c);
                    else (c.heart?hearts:c.tool?tools:c.dagger?wanderer:c.cloakless?cloakless:knight).Add(c.name,c);
                }
                int aquatic=0,cells=0;
                foreach(Clip c in knight.Values)if(c.kind==Act.Water){aquatic++;cells+=c.Count;}
                M.Check(knight.Count==461&&cloakless.Count==169&&tools.Count==62&&hearts.Count==7&&
                    sceneCount==127&&captureLibraries.Count==15&&pictures.Count==274&&layers[120].name=="F_Mouth_O"&&aquatic==17&&cells==133,"body data");
                GuardCel.Read(r,knight);
                cupUV=V.Read(r);
                M.Check(cupUV.x>=0&&cupUV.x+120f/1664<=1&&cupUV.y>=120f/1664&&cupUV.y<=1,"basket");
                rear=new RearRig(r);
                hud=Art(r,1024,1024);title=Art(r,2176,1088);
                int bytes=r.ReadInt32();M.Check(bytes>0&&bytes<8000000&&stream.Position+bytes+4==length,"atlas");
                png=r.ReadBytes(bytes);
                M.Check(Encoding.ASCII.GetString(r.ReadBytes(4))=="DONE"&&wanderer.Count==14&&hunter.Count==13&&reaper.Count==18&&
                    beast.Count==31&&rage.Count==5&&shaman.Count==15&&architect.Count==17&&witch.Count==20&&
                    seafarer.Count==31&&poweredDash.Count==1&&oldDrill.Count==2&&oldLash.Count==1,"complete");
            }
        }
    }
}
