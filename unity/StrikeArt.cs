using System;
using System.Collections.Generic;
using UnityEngine;
using Sakiko.Live;

public sealed partial class SakikoMotion {
    StrikeArt strokeArt;
    bool artFault;
    void StopStrokes(){
        if(strokeArt!=null){strokeArt.Dispose();strokeArt=null;}
    }
    void UpdateStrokes(){
        if(artFault)return;
        try{
            if(!shown||hidden!=native||!layer||!layer.enabled||!hero||!source||actor.VisualInput.clip==null){
                if(strokeArt!=null)strokeArt.Reset();
                return;
            }
            var group=hero.CurrentConfigGroup;
            Crest set=strikes.Equipped;
            if(group==null||!group.ActiveRoot||!StrikeArt.Supports(set)){
                if(strokeArt!=null)strokeArt.Reset();
                return;
            }
            if(strokeArt==null)strokeArt=new StrikeArt();
            strokeArt.Render(group,set,actor,layer,scale,tint,sheet,main,Time.deltaTime);
        }catch(Exception e){
            artFault=true;StopStrokes();
            Logger.LogWarning("Sword accents stopped. Native attack graphics remain active. "+e);
        }
    }
}

namespace Sakiko.Live {
    internal sealed partial class StrikeArt {
        // Subscribe just to DamagedEnemyGameObject on the equipped nail
        // objects. WillDamageEnemy and HitResponded also fire for blocked
        // attempts. No polling, damage patches, scene scans or hitboxes.
        sealed class Wire {
            internal StrikeArt owner;
            internal DamageEnemies sensor;
            internal int path;
            internal bool rage;
            internal void Damaged(GameObject target){
                if(owner==null||owner.error!=null)return;
                // Never let a presentation error escape into the game's
                // damage callback and interrupt the rest of its listeners.
                try{owner.Contact(this,target);}
                catch(Exception ex){owner.error=ex;}
            }
            internal void Detach(){
                owner=null;
                if(sensor)sensor.DamagedEnemyGameObject-=Damaged;
                sensor=null;
            }
        }
        readonly List<Wire> hooks=new List<Wire>(26);
        readonly List<DamageEnemies> found=new List<DamageEnemies>(12);
        readonly StrikeInk trail=new StrikeInk(4096,-1);
        readonly StrikeInk sparks=new StrikeInk(3072,1);
        HeroController.ConfigGroup bound;
        GameObject root;
        Transform player;
        Crest set;
        int scene;
        V center;
        Exception error;
        bool SpellBlade {get{return set==Crest.Shaman||set==Crest.Witch;}}
        public static bool Supports(Crest crest){
            return crest==Crest.Wanderer||crest==Crest.Hunter||crest==Crest.Beast||crest==Crest.Rage||
                   crest==Crest.Reaper||crest==Crest.Shaman||crest==Crest.Witch;
        }
        void Watch(GameObject origin,int path,bool rage){
            if(!origin)return;
            found.Clear();origin.GetComponentsInChildren<DamageEnemies>(true,found);
            for(int j=0;j<found.Count;j++){
                var sensor=found[j];
                if(!sensor)continue;
                bool duplicate=false;
                for(int i=0;i<hooks.Count;i++)if(hooks[i].sensor==sensor){duplicate=true;break;}
                if(duplicate)continue;
                var wire=new Wire{owner=this,sensor=sensor,path=path,rage=rage};
                hooks.Add(wire);sensor.DamagedEnemyGameObject+=wire.Damaged;
            }
            found.Clear();
        }
        void Watch(string id,int path,bool rage){
            Transform tr=root.transform.Find(id);
            if(tr)Watch(tr.gameObject,path,rage);
        }
        void Bind(HeroController.ConfigGroup group,Crest crest,Transform current){
            Reset();
            bound=group;root=group.ActiveRoot;set=crest;player=current;
            if(SpellBlade){BindSpellBlades(group);return;}
            if(crest==Crest.Beast||crest==Crest.Rage){
                Watch("Slash Rage",1,true);Watch("AltSlash Rage",2,true);
                Watch("UpSlash Rage",3,true);Watch("WallSlash Rage",6,true);
                Watch("DashSlash Rage",7,true);Watch("SpinSlashRage",12,true);
                Watch("SpinSlash",11,false);Watch("DashSlash",7,false);
            }else if(crest==Crest.Reaper){
                Watch("DashUpper Slash",17,false);Watch("DownSlash New",13,false);
            }
            if(crest==Crest.Wanderer)Watch("RecoilStab",10,false);
            Watch(group.NormalSlashObject,1,false);
            Watch(group.AlternateSlashObject,2,false);
            Watch(group.UpSlashObject,3,false);
            Watch(group.AltUpSlashObject,3,false);
            Watch(group.DownSlashObject,4,false);
            Watch(group.AltDownSlashObject,5,false);
            Watch(group.WallSlashObject,6,false);
            Watch(group.DashStab,7,false);Watch(group.DashStabAlt,8,false);
            Watch(group.ChargeSlash,9,false);
        }
        void Erase(){
            runCount=0;lastStroke=null;lastFrame=0;
            ClearSpellMarks();
            hitCount=0;trail.Hide();sparks.Hide();
        }
        public void Reset(){
            if(bound==null&&hooks.Count==0)return;
            for(int i=0;i<hooks.Count;i++)hooks[i].Detach();
            hooks.Clear();found.Clear();
            UnbindSpellBlades();
            bound=null;root=null;player=null;set=Crest.None;Erase();
        }
        public void Dispose(){
            Reset();trail.Dispose();sparks.Dispose();
        }
        static V Room(Vector3 point){return new V(64*point.x,-64*point.y);}
        static V Project(Matrix4x4 transform,V origin,V scale,V p){
            return Room(transform.MultiplyPoint3x4(new Vector3((p.x+origin.x)*scale.x,(p.y+origin.y)*scale.y,0)));
        }
        public void Render(HeroController.ConfigGroup group,Crest crest,Motion actor,MeshRenderer layer,
                           Vector3 size,Color32 tint,Texture2D page,int main,float dt){
            if(error!=null)throw new InvalidOperationException("Enemy contact",error);
            var tr=layer.transform;
            if(!ReferenceEquals(group,bound)||root!=group.ActiveRoot||player!=tr)
                Bind(group,crest,tr);
            set=crest;
            V now=Room(tr.position);
            int room=UnityEngine.SceneManagement.SceneManager.GetActiveScene().handle;
            if(scene!=room||(now-center).Mag>448)Erase();
            scene=room;center=now;
            dt=M.Clamp(dt,0,.10f);
            Input u=actor.VisualInput;
            Clip c=u.clip;
            // A special or concealed body must never inherit a ghost blade.
            if(c==null||c.kind==Act.Collapse||c.kind==Act.Revive||c.kind==Act.Seat||
               c.kind==Act.Music||c.kind==Act.Chart||actor.BackVisible||tint.a==0){
                Erase();return;
            }
            if(SpellBlade){
                SpellCuts(u,actor,layer,size,tint,page,main,dt);
                return;
            }
            bool swing=c.kind==Act.Attack&&c.route>0&&Supports(c.crest)&&
                       (c.crest==set||c.Feral&&(set==Crest.Beast||set==Crest.Rage))&&
                       !actor.Stowed&&u.circlet<=0;
            if(!swing&&runCount==0&&hitCount==0){lastStroke=null;return;}
            trail.Begin(layer,tint);sparks.Begin(layer,tint);
            if(swing){
                V scale=new V(-size.x*actor.TurnWidth/64,-size.y/64);
                V shift=actor.SkillOffset+new V(actor.WallShift,actor.BodyOffset+actor.Dip);
                Matrix4x4 matrix=tr.localToWorldMatrix;
                V guard=Project(matrix,shift,scale,actor.guard),tip=Project(matrix,shift,scale,actor.tip);
                float power=c.dagger?actor.DaggerLight:c.wheel!=null?.76f:actor.EdgeWeight;
                Stroke(u,guard,tip,power,dt);
            }else{
                lastStroke=null;
                AgeTrail(dt);
                if(c.kind==Act.Attack||c.kind==Act.Guard||c.kind==Act.Stagger||u.circlet>0)runCount=0;
            }
            if(runCount>1)DrawTrail();
            DrawHits(dt);
            trail.End(layer,page,main);sparks.End(layer,page,main);
        }
    }
}
