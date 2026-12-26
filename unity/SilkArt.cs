using System;
using UnityEngine;
using Sakiko.Live;

public sealed partial class SakikoMotion {
    SilkArt silkArt;
    bool silkFault;
    void StopSilk(){
        if(silkArt!=null){silkArt.Dispose();silkArt=null;}
    }
    void UpdateSilk(){
        if(silkFault)return;
        try{
            if(!shown||hidden!=native||!layer||!layer.enabled||!hero||!source||
               actor.VisualInput.clip==null||actor.BackVisible||tint.a==0||actor.BodyOpacity<=0){
                if(silkArt!=null)silkArt.Reset();
                return;
            }
            if(silkArt==null){
                if(!SilkArt.Skill(actor.VisualInput.clip))return;
                silkArt=new SilkArt();
            }
            silkArt.Render(source.transform,actor,flight,layer,scale,tint,sheet,main,Time.deltaTime);
        }catch(Exception e){
            silkFault=true;StopSilk();
            Logger.LogWarning("Silk accents disabled. Returned the skill sprites to the game. "+e);
        }
    }
}

namespace Sakiko.Live {
    // All six skills use Stage's projection. Placed cuts and hits live in
    // room pixels, so the next turn cannot mirror their positions.
    internal abstract class SilkPlane {
        protected const int Ice=0xf6fbff, Pearl=0xe7e6ff, Lilac=0xbdaff3, Blue=0x898cdc, Gold=0xf9d69c;
        protected V center,face,hand;
        protected float unit=1;
        V scale,shift;
        Matrix4x4 matrix;
        protected void Pose(Motion actor,MeshRenderer layer,Vector3 size){
            matrix=layer.transform.localToWorldMatrix;
            scale=new V(-size.x*actor.TurnWidth/64,-size.y/64);
            shift=actor.SkillOffset+new V(actor.WallShift,actor.BodyOffset+actor.Dip);
            hand=Project(actor.wrist);face=Project(actor.head);
            unit=M.Clamp((Project(actor.head+new V(0,32))-face).Mag/32,.3f,2.5f);
        }
        protected static V Room(Vector3 p){return new V(64*p.x,-64*p.y);}
        protected static V Across(V v){return new V(-v.y,v.x);}
        protected static V Axis(V v){return v*(1/Math.Max(.01f,v.Mag));}
        protected V Project(V p){
            return Room(matrix.MultiplyPoint3x4(new Vector3((p.x+shift.x)*scale.x,(p.y+shift.y)*scale.y,0)));
        }
        protected float FaceClear(V p){
            V d=(p-face)*(1/unit);
            d.x*=.91f;
            return M.Smooth((d.Mag-34)/23);
        }
        protected static void Strip(StrikeInk ink,V a,V b,V widthA,V widthB,int edge,int wash,float va,float vb,float fade){
            ink.Band(a+widthA,b+widthB,b-widthB,a-widthA,edge,wash,va,vb,fade);
        }
    }
    internal sealed partial class SilkArt : SilkPlane {
        const string Sphere="Special Attacks/Sphere Ball/Ball";
        const string Needle="Special Attacks/Needle Throw/needle_throw_simple/";
        readonly StrikeInk far=new StrikeInk(9728,-1,"Sakiko | Silk behind");
        readonly StrikeInk near=new StrikeInk(9728,1,"Sakiko | Silk in front");
        readonly StrikeInk line=new StrikeInk(1792,-1,"Sakiko | Singing thread");
        readonly StrikeInk sparks=new StrikeInk(1664,1,"Sakiko | Silk contacts");
        Transform root;
        int scene;
        bool live;
        Exception fault;

        // Never borrow the grappling needle, the thrown tools or an ambient
        // sphere from a different actor.
        internal static bool Skill(Clip c){
            return c.kind==Act.Storm||c.kind==Act.Cast&&c.name.StartsWith("NeedleThrow ",StringComparison.Ordinal);
        }
        T Find<T>(string path) where T:Component {
            Transform t=root.Find(path);
            return t?t.GetComponent<T>():null;
        }
        // An animated SpriteRenderer retains its enabled flag, animator,
        // collision, and child effects. Only replace its colour pass while
        // both portions of our own sphere are actually available.
        sealed class Shell {
            internal SpriteRenderer art;
            SpriteRenderer under;
            bool owned;
            internal float Visible {
                get{
                    return art&&art.enabled&&art.gameObject.activeInHierarchy&&art.sprite&&
                        (owned||!art.forceRenderingOff)?art.color.a:0;
                }
            }
            internal void Replace(bool ready){
                if(!ready&&under)under.enabled=false;
                if(!art){owned=false;return;}
                if(ready&&Visible>0){art.forceRenderingOff=true;owned=true;}
                else if(owned){art.forceRenderingOff=false;owned=false;}
            }
            // Let the actual eight-cell storm continue changing silhouettes.
            // Reference its current sprite in memory, shifted behind the actor.
            // Do not move the native object, its animator or the damage volume.
            internal void Background(bool ready,MeshRenderer layer,float strength,bool zap){
                if(!ready||Visible<=0||!art.sharedMaterial){Replace(false);return;}
                if(!under){
                    var go=new GameObject("Sakiko | Storm undercurrent");
                    go.hideFlags=HideFlags.HideAndDontSave;
                    go.transform.SetParent(art.transform,false);
                    under=go.AddComponent<SpriteRenderer>();under.enabled=false;
                    under.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
                    under.receiveShadows=false;
                }
                if(under.transform.parent!=art.transform)under.transform.SetParent(art.transform,false);
                under.gameObject.layer=art.gameObject.layer;
                under.sortingLayerID=layer.sortingLayerID;under.sortingOrder=layer.sortingOrder;
                Vector3 pos=art.transform.position;pos.z=layer.transform.position.z+.016f;
                under.transform.position=pos;
                if(under.sharedMaterial!=art.sharedMaterial)under.sharedMaterial=art.sharedMaterial;
                under.flipX=art.flipX;under.flipY=art.flipY;under.sprite=art.sprite;
                float a=art.color.a*strength;
                under.color=zap?new Color(1,.88f,.76f,a):new Color(.60f,.66f,.91f,a);
                under.enabled=true;
                Replace(true);
            }
            internal void Release(){
                Replace(false);
                if(under)UnityEngine.Object.Destroy(under.gameObject);
                under=null;art=null;
            }
        }
        readonly Shell plain=new Shell(),charged=new Shell();
        CircleCollider2D bubble;
        DamageEnemies sphereDamage,spearDamage;
        void Bind(Transform player,int room){
            Reset();root=player;scene=room;
            bubble=Find<CircleCollider2D>(Sphere);
            plain.art=Find<SpriteRenderer>(Sphere+"/thread_sphere_effect_basic");
            charged.art=Find<SpriteRenderer>(Sphere+"/thread_sphere_effect_zap");
            sphereDamage=Find<DamageEnemies>(Sphere);
            spearDamage=Find<DamageEnemies>(Flight.Spear+"/Needle Damage");
            if(sphereDamage)sphereDamage.DamagedEnemyGameObject+=StormHit;
            if(spearDamage)spearDamage.DamagedEnemyGameObject+=SpearHit;
            BindThread();
        }
        void Clear(){
            plain.Replace(false);charged.Replace(false);TintThread(false);
            far.Hide();near.Hide();line.Hide();sparks.Hide();
            StopStorm();drifting=false;StopSpear();count=0;live=false;
        }
        internal void Reset(){
            if(live||count>0||root!=null)Clear();
            if(sphereDamage)sphereDamage.DamagedEnemyGameObject-=StormHit;
            if(spearDamage)spearDamage.DamagedEnemyGameObject-=SpearHit;
            sphereDamage=spearDamage=null;
            bubble=null;plain.Release();charged.Release();tether.Release();root=null;
        }
        internal void Dispose(){
            Reset();far.Dispose();near.Dispose();line.Dispose();sparks.Dispose();
        }
        internal void Render(Transform player,Motion actor,Flight flight,MeshRenderer layer,Vector3 size,
                             Color32 tint,Texture2D page,int main,float dt){
            if(fault!=null)throw new InvalidOperationException("Silk contact",fault);
            Input u=actor.VisualInput;
            bool active=Skill(u.clip);
            if(!active&&count==0&&!drifting&&!haveRoses){
                if(live)Clear();
                if(root&&root!=player)Reset();
                return;
            }
            int room=UnityEngine.SceneManagement.SceneManager.GetActiveScene().handle;
            if(root!=player||scene!=room)Bind(player,room);
            V at=Room(player.position);
            if(live&&(at-center).Mag>448)Clear();
            if(!active&&count==0&&!drifting&&!haveRoses)return;
            center=at;live=true;
            dt=M.Clamp(dt,0,.09f);
            Pose(actor,layer,size);
            tint.a=(byte)(tint.a*M.Sat(actor.BodyOpacity));
            bool storm=u.clip.kind==Act.Storm,spear=active&&!storm;
            bool outNow=spear&&flight!=null&&flight.IsSpear;
            MeshRenderer owner=outNow?flight.Layer:layer;
            far.Begin(owner,tint);near.Begin(owner,tint);
            line.Begin(layer,tint);sparks.Begin(layer,tint);
            bool replace=false;
            if(storm)replace=DrawStorm(actor,u,dt);
            else{
                if(casting&&litStorm&&!spear)ReleaseRoses();
                if(spear)drifting=false;
                StopStorm();
                FallRoses(dt);
            }
            if(spear){
                AgeWake(dt);
                DrawSpear(actor,flight,outNow,u,dt);
                FireBeat();
                SpearWake();
            }
            else StopSpear();
            DrawContacts(dt);
            far.End(owner,page,main);near.End(owner,page,main);
            line.End(layer,page,main);sparks.End(layer,page,main);
            replace=replace&&((far.HasInk&&near.HasInk)||u.clip.name=="AirSphere End");
            plain.Background(replace,layer,underLight,false);
            charged.Background(replace,layer,underLight,true);
            TintThread(outNow);
        }
    }
}
