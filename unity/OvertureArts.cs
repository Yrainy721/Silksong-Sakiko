using System;
using UnityEngine;
using Sakiko.Live;

public sealed partial class SakikoMotion {
    OvertureArts overtureArts;
    bool overtureFault;
    void StopOvertureArts(){
        if(overtureArts!=null){overtureArts.Dispose();overtureArts=null;}
    }
    void UpdateOvertureArts(){
        if(overtureFault)return;
        try{
            if(!hero||hero.cState==null||hero.cState.dead||hero.cState.hazardDeath||
               hero.cState.hazardRespawning||!source||!layer||!source.gameObject.activeInHierarchy){
                if(overtureArts!=null)overtureArts.Reset();
                return;
            }
            bool body=shown&&hidden==native&&layer.enabled&&actor.VisualInput.clip!=null&&
                      !actor.BackVisible&&tint.a>0&&actor.BodyOpacity>0;
            if(overtureArts==null){
                if(!body||!OvertureArts.Skill(actor.VisualInput.clip))return;
                overtureArts=new OvertureArts(bank,main);
            }
            overtureArts.Render(hero,body?actor:null,layer,scale,tint,sheet,main,Time.deltaTime);
        }catch(Exception err){
            overtureFault=true;StopOvertureArts();
            Logger.LogWarning("Rune Rage and Pale Nails accents stopped. Returned native graphics. "+err);
        }
    }
}

namespace Sakiko.Live {
    // Hero casts and their independent children use separate clocks.
    // Finishing the player's nine-frame pose must not stop homing swords,
    // and returning to idle must not cancel a delayed blast.
    internal sealed partial class OvertureArts : SilkPlane {
        const int Wine=0x765194,Glass=0x9e92ea,Warm=0xffedc7;
        readonly StrikeInk glass=new StrikeInk(14208,-1,"Sakiko | Rose glass");
        readonly StrikeInk edge=new StrikeInk(6400,1,"Sakiko | Fractured rim");
        readonly StrikeInk dust=new StrikeInk(3456,1,"Sakiko | Gilded fragments");
        readonly StrikeInk wake=new StrikeInk(4096,-1,"Sakiko | Comet silk");
        HeroController owner;
        int room;
        bool painted,casting,bodyPresent;
        Color32 light;
        V palm;
        Exception fault;
        internal OvertureArts(Bank bank,int main){
            for(int i=0;i<claws.Length;i++)claws[i]=new Claw(this,bank,main,i);
            for(int i=0;i<runes.Length;i++)runes[i]=new Rune(this);
        }
        internal static bool Skill(Clip c){return c.kind==Act.SilkBurst||c.kind==Act.Volley;}
        static T Part<T>(Transform root,string path) where T:Component{
            Transform t=root.Find(path);return t?t.GetComponent<T>():null;
        }
        void Hide(){
            painted=false;glass.Hide();edge.Hide();dust.Hide();wake.Hide();
        }
        internal void Reset(){
            if(!owner&&!painted&&room==0)return;
            Hide();owner=null;room=0;casting=false;
            ResetRunes();ResetClaws();contactCount=0;
        }
        internal void Dispose(){
            Reset();
            for(int i=0;i<claws.Length;i++)claws[i].steel.Dispose();
            glass.Dispose();edge.Dispose();dust.Dispose();wake.Dispose();
        }
        internal void Render(HeroController h,Motion actor,MeshRenderer layer,Vector3 size,
                             Color32 tint,Texture2D page,int main,float dt){
            if(fault!=null)throw new InvalidOperationException("Silk contact",fault);
            Input u=actor==null?new Input():actor.VisualInput;
            bool burst=u.clip!=null&&u.clip.kind==Act.SilkBurst;
            bool volley=u.clip!=null&&u.clip.kind==Act.Volley;
            if(!burst&&!volley&&!painted&&!casting&&contactCount==0)return;
            int scene=UnityEngine.SceneManagement.SceneManager.GetActiveScene().handle;
            V now=Room(h.transform.position);
            if(owner!=h||room!=scene||(now-center).Mag>650){
                Reset();
                if(!burst&&!volley)return;
                owner=h;room=scene;light=tint;
            }
            center=now;bodyPresent=actor!=null;
            if(bodyPresent){
                Pose(actor,layer,size);palm=Project(actor.FreeHand);
                light=tint;
            }else face=center+new V(0,-5000);
            dt=M.Clamp(dt,0,.1f);
            // Stay on the hero's material and sorting layer, even if a
            // pooled source lives across additive scene boundaries.
            glass.Begin(layer,light);edge.Begin(layer,light);
            dust.Begin(layer,light);wake.Begin(layer,light);
            bool runesAlive=Runes(burst,u,dt);
            bool clawsAlive=Claws(volley,u,layer,page,main,dt);
            casting=burst;
            DrawContacts(dt);
            if(!burst&&!volley&&!runesAlive&&!clawsAlive&&contactCount==0){
                Hide();return;
            }
            painted=true;
            glass.End(layer,page,main);edge.End(layer,page,main);
            wake.End(layer,page,main);dust.End(layer,page,main);
        }
        float ClearAt(V p){
            if(!bodyPresent)return 1;
            return FaceClear(p)*M.Smooth(((p-hand).Mag/unit-11)/14)*M.Smooth(((p-palm).Mag/unit-11)/14);
        }
        static float Distance(V p,V a,V b){
            V axis=b-a,d=p-a;
            return (d-axis*M.Sat((d.x*axis.x+d.y*axis.y)/Math.Max(.01f,axis.x*axis.x+axis.y*axis.y))).Mag;
        }

        // Subscribe before the active damage cells. Store positions only;
        // returning a projectile to its pool cannot drag a mark away.
        abstract class Track {
            internal readonly OvertureArts art;
            internal GameObject root;
            internal DamageEnemies damage;
            internal V at,axis;
            internal bool charged;
            internal Track(OvertureArts target){art=target;}
            internal void Listen(GameObject obj,DamageEnemies hit){
                root=obj;damage=hit;
                if(damage)damage.DamagedEnemyGameObject+=Contact;
            }
            internal virtual void Release(){
                if(damage)damage.DamagedEnemyGameObject-=Contact;
                damage=null;root=null;
            }
            void Contact(GameObject enemy){
                if(!damage||!root||!enemy||art.fault!=null)return;
                SakikoMotion.ObserveHit(enemy);
                try{art.Mark(this,enemy);}
                catch(Exception ex){art.fault=ex;}
            }
        }
        struct MarkData {
            internal int source,target;
            internal V point,axis;
            internal float age,strength;
            internal bool blade,zap;
        }
        readonly MarkData[] marks=new MarkData[18];
        int contactCount;
        void Mark(Track source,GameObject enemy){
            if(!owner||contactCount>=marks.Length)return;
            int id=enemy.GetInstanceID(),emitter=source.damage.GetInstanceID();
            var collider=enemy.GetComponent<Collider2D>();
            V pos=Room(enemy.transform.position);
            bool blade=source is Claw;
            V from=source.at;
            if(blade){
                var pin=source.root.transform;
                from=Room(pin.TransformPoint(new Vector3(-102f/64,0,0)));
            }
            if(collider&&collider.isActiveAndEnabled){
                var closest=collider.ClosestPoint(new Vector2(from.x/64,-from.y/64));
                pos=new V(closest.x*64,-closest.y*64);
            }
            if(!((pos-from).Mag<920))return;
            int overlap=0;
            for(int i=0;i<contactCount;i++){
                if(marks[i].age>.065f)continue;
                if(marks[i].source==emitter&&marks[i].target==id)return;
                if((marks[i].point-pos).Mag<100)overlap++;
            }
            if(overlap>=3)return;
            V dir=blade?Axis(Room(source.root.transform.TransformVector(Vector3.left))):Axis(pos-from);
            if(dir.Mag<.5f)dir=new V(1,0);
            marks[contactCount++]=new MarkData{source=emitter,target=id,point=pos,axis=dir,
                blade=blade,zap=source.charged,strength=1/(1+.54f*overlap)};
        }
        void DrawContacts(float dt){
            for(int i=contactCount-1;i>=0;i--){
                MarkData hit=marks[i];float t=hit.age/(hit.blade?.192f:.161f);
                if(t>=1){marks[i]=marks[--contactCount];continue;}
                V p=hit.point,x=hit.axis,y=Across(x);
                float kick=t*(2-t),a=hit.strength*(1-M.Smooth(t)),k=unit*(hit.blade?1.12f:.92f);
                float alpha=a*ClearAt(p);
                int rim=hit.zap?Gold:Lilac;
                glass.Facet(p,x*(k*(42-12*t)),k*13,Ice,rim,a*.77f);
                dust.Star(p,k*(23-14*t),x.Bearing+(hit.blade?12:39),Gold,alpha);
                if(hit.blade){
                    V slash=Axis(y-x*.52f)*(k*(23+28*kick));
                    (Distance(face,p-slash,p+slash)<52*unit?glass:dust).Facet(p,slash,3.6f*k,Ice,Gold,alpha);
                }
                for(int j=0;j<8;j++){
                    float seed=M.Wrap(j*.618034f+.14f);
                    V dir=hit.blade?Axis(x*(j<6?1:-.62f)+y*((j%2==0?1:-1)*(.2f+seed*1.47f))):
                        V.Ray(x.Bearing+j*45+seed*16,1);
                    V q=p+dir*(k*(5+kick*(27+seed*43)))+new V(0,k*t*t*12);
                    dust.Facet(q,dir*(k*(7+seed*11)*(1-t*.77f)),k*(2.2f+2*seed),
                        j%3==0?Gold:Ice,rim,a*ClearAt(q));
                }
                marks[i].age+=dt;
            }
        }
    }
}
