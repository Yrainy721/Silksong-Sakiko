using System;
using System.Collections.Generic;
using UnityEngine;

namespace Sakiko.Live {
    // Restrict duplicate Knight names to the equipped weapon group. A change
    // of crest, hero or action must also retire the previous effect clock.
    internal sealed class CrestWeapons {
        GameObject carrier,tool;
        HeroController.ConfigGroup group;
        PolygonCollider2D shape,second,legacyDown,drivingDown,dash,boost;
        static readonly int[] retaliation={59,60,61,62,11,64,12};
        tk2dSpriteAnimator light;
        MeshRenderer surface;
        tk2dSprite stripe;
        SpriteRenderer charged;
        Animator chargeClock;
        Sprite seen;
        int chargeCell;
        readonly List<Vector2> points=new List<Vector2>(24);
        bool tracked;
        float lastBody,lastContact;
        V launchDelta,launchAxes;
        Clip bound;
        Crest equipped;
        public Crest Equipped {get{return equipped;}}
        public static Crest Identify(GameObject root){
            if(!root)return Crest.None;
            string name=root.name;
            return name=="Wanderer"?Crest.Wanderer:name=="Default"?Crest.Hunter:
                name=="Scythe"?Crest.Reaper:name=="Warrior"?Crest.Beast:
                name=="Shaman"?Crest.Shaman:name=="Toolmaster"?Crest.Architect:
                name=="Witch"?Crest.Witch:name=="Seafarer"?Crest.Seafarer:Crest.None;
        }
        public bool Select(HeroController.ConfigGroup next,Bank bank,string name,int i,int count,string sprite,tk2dSprite actor,bool fury,out Clip clip){
            clip=null;
            if(next==null||!next.ActiveRoot){Reset();return false;}
            if(!ReferenceEquals(next,group)||carrier!=next.ActiveRoot){
                carrier=next.ActiveRoot;group=next;
                ClearStroke();equipped=Identify(carrier);
                legacyDown=drivingDown=dash=boost=null;
                if(equipped==Crest.Architect||equipped==Crest.Witch){
                    legacyDown=Polygon(group.DownSlashObject);
                    drivingDown=Polygon(Child("DownSlash New"));
                    if(equipped==Crest.Architect){
                        dash=Polygon(group.DashStab);
                        boost=Polygon(Child("Dash Stab Charged"));
                    }
                }
            }
            if(equipped==Crest.None)return false;
            // Frenzy changes in place, including during a held animation.
            // Only five attacks override the Warrior clip. Dedicated spin and
            // bind clips keep their own names and their own attack objects.
            if(equipped==Crest.Beast||equipped==Crest.Rage)
                equipped=fury?Crest.Rage:Crest.Beast;
            Crest variant=equipped;
            if(equipped==Crest.Architect&&name=="Dash Attack"&&boost&&
               (Active(boost)||(!Active(dash)&&boost.gameObject.activeInHierarchy&&
                (!dash||!dash.gameObject.activeInHierarchy))))variant=Crest.PoweredDash;
            if((equipped==Crest.Architect||equipped==Crest.Witch)&&
               (name=="DownSpike"||equipped==Crest.Architect&&name=="Drill Grind")&&
               Active(legacyDown)&&!Active(drivingDown))
                variant=equipped==Crest.Architect?Crest.OldDrill:Crest.OldLash;
            bool found=bank.Armory(variant).TryGetValue(name,out clip);
            if(found&&variant==Crest.Witch&&name=="Revenge Slash"){
                // Five of the seven valid Whip cells have an empty name.
                found=count==retaliation.Length&&i>=0&&i<count&&actor&&actor.Collection&&
                    actor.Collection.spriteCollectionName=="Hornet CrestWeapon Whip Cln"&&
                    actor.spriteId==retaliation[i]&&(string.IsNullOrEmpty(sprite)||clip.Match(i,count,sprite));
            }else if(found)found=clip.Match(i,count,sprite);
            if(!found&&equipped==Crest.Rage)
                found=bank.beast.TryGetValue(name,out clip)&&clip.Match(i,count,sprite);
            if(bound!=null&&(!found||clip!=bound))ClearStroke();
            return found;
        }
        void ClearStroke(){
            light=null;surface=null;stripe=null;tracked=false;bound=null;
            lastBody=lastContact=0;launchDelta=launchAxes=new V();
            tool=null;shape=null;second=null;charged=null;chargeClock=null;
            seen=null;chargeCell=-1;
        }
        public void Reset(){
            carrier=null;group=null;equipped=Crest.None;
            legacyDown=drivingDown=dash=boost=null;ClearStroke();
        }
        static PolygonCollider2D Polygon(GameObject obj){return obj?obj.GetComponent<PolygonCollider2D>():null;}
        static GameObject Under(GameObject obj,string path){
            var tr=obj?obj.transform.Find(path):null;
            return tr?tr.gameObject:null;
        }
        GameObject Child(string name){
            var t=carrier.transform.Find(name);
            return t?t.gameObject:null;
        }
        void Bind(Clip clip){
            ClearStroke();
            bound=clip;
            int route=clip.route;
            bool rage=clip.crest==Crest.Rage;
            switch(route){
                case 1:tool=rage?Child("Slash Rage"):group.NormalSlashObject;break;
                case 2:tool=rage?Child("AltSlash Rage"):group.AlternateSlashObject;break;
                case 3:tool=rage?Child("UpSlash Rage"):group.UpSlashObject;break;
                case 4:tool=equipped==Crest.Seafarer?Child("Downstab"):group.DownSlashObject;break;
                case 5:tool=group.AltDownSlashObject;break;
                case 6:tool=rage?Child("WallSlash Rage"):group.WallSlashObject;break;
                case 7:
                    tool=equipped==Crest.Witch?Under(group.DashStab,"Dash Stab 1"):
                         equipped==Crest.Seafarer?Child("Dash Stab"):
                         clip.NewStyle?Child(rage?"DashSlash Rage":"DashSlash"):group.DashStab;break;
                case 11:tool=Child("SpinSlash");break;
                case 12:tool=Child("SpinSlashRage");break;
                case 8:tool=equipped==Crest.Witch?Under(group.DashStab,"Dash Stab 2"):group.DashStabAlt;break;
                case 9:tool=group.ChargeSlash;break;
                case 10:var stab=carrier.transform.Find("RecoilStab");tool=stab?stab.gameObject:null;break;
                case 13:tool=Child("DownSlash New");break;
                case 14:tool=Child("DownSlash New Charged");break;
                case 15:tool=Child("Dash Stab Charged");break;
                case 16:tool=Child("RevengeSlash");break;
                case 17:tool=Child("DashUpper Slash");break;
                case 18:tool=Child("Slash Tear");break;
                case 19:tool=Child("AltSlash Tear");break;
                case 20:tool=Child("UpSlash Tear");break;
                case 21:tool=Child("Downstab Tear");break;
                case 22:tool=Child("Dash Attack Tear");break;
                default:tool=null;break;
            }
            if(!tool)return;
            if(route==9&&equipped==Crest.Reaper){
                charged=tool.GetComponent<SpriteRenderer>();
                chargeClock=tool.GetComponent<Animator>();return;
            }
            if(route==9&&clip.Expansion){
                string id=equipped==Crest.Architect?"damager/damager front":
                          equipped==Crest.Witch?"damager 01":"slash 01";
                shape=Polygon(Under(tool,id));
                if(equipped==Crest.Witch)second=Polygon(Under(tool,"damager 02"));
                return;
            }
            if(route==9&&equipped==Crest.Hunter){
                var a=tool.transform.Find("slash 01");var b=tool.transform.Find("slash 02");
                shape=a?a.GetComponent<PolygonCollider2D>():null;
                second=b?b.GetComponent<PolygonCollider2D>():null;
                return;
            }
            shape=tool.GetComponent<PolygonCollider2D>();
            if(clip.Directed||clip.Paired||clip.DaggerDown||clip.curve!=null&&clip.curve.lit>0){
                light=tool.GetComponent<tk2dSpriteAnimator>();
                surface=tool.GetComponent<MeshRenderer>();
                stripe=tool.GetComponent<tk2dSprite>();
            }
        }
        // NailSlash runs its own clip, sometimes at a different speed. Read
        // the renderer that owns the visible stripe, never restart its clock.
        // Only the visual pose is sampled here. The player has a separate
        // animator that retains ownership of attacks, events and movement.
        public float OnTrail(Clip c,float body){
            if(c.Extended)return body;
            if(!(c.Directed||c.Paired||c.DaggerDown)||bound!=c||!light||!surface||!stripe){
                tracked=false;return body;
            }
            float delta=body-lastBody;
            if(delta<-.005f)tracked=false;
            lastBody=body;
            bool down=c.DaggerDown,direct=c.route==3||c.Paired||down;
            int end=down?4:3;
            string trail=down?"DownSlashEffect":c.route==2?"SlashEffectAlt":"SlashEffect";
            string glow=down?"DownSlashEffect_Glow":c.route==2?"SlashEffectAlt_Glow":"SlashEffect_Glow";
            var fx=light.CurrentClip;
            if(surface.enabled&&!surface.forceRenderingOff&&surface.gameObject.activeInHierarchy&&
               fx!=null&&fx.frames!=null&&fx.frames.Length>=end&&
               (direct?fx.name==trail||fx.name==glow:fx.name=="DashStabEffect"||fx.name=="DashStab_Glow")){
                int cell=light.CurrentFrame;
                if(cell>=0&&cell<end&&fx.frames[cell]!=null&&
                    stripe.spriteId==fx.frames[cell].spriteId&&stripe.Collection==fx.frames[cell].spriteCollection){
                    float rate=light.ClipFps>0?light.ClipFps:fx.fps;
                    float time=light.ClipTimeSeconds*rate;
                    if(time>=0&&time<32){
                        // The sprite wins when a hold advances time but not
                        // the rendered cell. Stay inside this specific band.
                        time=cell+M.Clamp(time-cell,0,.9999f);
                        // A late first stripe must not play the opening twice.
                        if((c.Paired||down)&&tracked&&time<lastContact)time=lastContact;
                        tracked=true;
                        lastContact=direct?time:2+time*c.fps/25f;
                        return lastContact;
                    }
                }
            }
            if(!tracked)return body;
            if(down){
                // Only the final bright cell completes the arc. A missing
                // stripe or a disabled attack midway must not jump to rest.
                lastContact+=Math.Max(0,delta);
                return Math.Min(c.Count,lastContact);
            }
            // The first dark tick starts recovery. A slowed or accelerated
            // flash must never send the pose back to the wind-up.
            float release=direct?3:2+3*c.fps/25f;
            if(lastContact<release)lastContact=release;
            else lastContact+=Math.Max(0,delta);
            return Math.Min(c.Count,lastContact);
        }
        // The Reaper charge has a Unity Animator and a separate SpriteRenderer.
        // Its first lit drawing is 0002. Derive the cell from the displayed
        // sprite and clamp the subframe to that cell even during hitstop.
        bool ChargeTick(out float time){
            time=0;
            if(!charged||!charged.enabled||charged.forceRenderingOff||!charged.sprite)return false;
            if(charged.sprite!=seen){
                seen=charged.sprite;
                const string prefix="attack_charge_slash_effect_scythe";
                int n;string id=seen.name;
                chargeCell=id.StartsWith(prefix,StringComparison.Ordinal)&&
                    int.TryParse(id.Substring(prefix.Length),out n)?n-2:-1;
            }
            if(chargeCell<0||chargeCell>=bound.curve.lit)return false;
            time=chargeCell+.5f;
            if(chargeClock&&chargeClock.isActiveAndEnabled&&chargeClock.isInitialized&&chargeClock.layerCount>0){
                float t=chargeClock.GetCurrentAnimatorStateInfo(0).normalizedTime*6;
                if(t>=0&&t<12)time=M.Clamp(t,chargeCell,chargeCell+.9999f);
            }
            return true;
        }
        bool TrailTick(CrestCurve path,out float time){
            time=0;
            if(!tool.activeInHierarchy||path.lit==0)return false;
            if(charged)return ChargeTick(out time);
            if(!light||!surface||!stripe||!surface.enabled||surface.forceRenderingOff)return false;
            var fx=light.CurrentClip;
            if(fx==null||fx.frames==null||!(fx.name==path.effect||fx.name==path.glow||
                bound.route==7&&fx.name=="DashStab_Glow"))return false;
            int cell=light.CurrentFrame;
            if(cell<0||cell>=path.lit||cell>=fx.frames.Length)return false;
            var painted=fx.frames[cell];
            if(painted==null||stripe.spriteId!=painted.spriteId||stripe.Collection!=painted.spriteCollection)return false;
            float t=light.ClipTimeSeconds*(light.ClipFps>0?light.ClipFps:fx.fps);
            if(!(t>=0&&t<64))return false;
            time=M.Clamp(t,cell,cell+.9999f);
            return true;
        }
        bool TimeStroke(Clip c,float body,ref Reach g){
            float t,delta=body-lastBody;
            if(delta<-.005f){tracked=false;launchDelta=launchAxes=new V();}
            lastBody=body;
            bool lit=TrailTick(c.curve,out t);
            // A cancelled attack can leave its last sprite on the same
            // emitter during a new wind-up. Ignore that spent cell until
            // the new light starts, or the pose would jump to recovery.
            if(lit&&c.PointCut&&!tracked&&c.curve.BodyTime(c,body)<.74f&&t>=c.curve.lit-1.15f)lit=false;
            if(lit&&c.SpellPair&&!tracked&&c.curve.BodyTime(c,body)<1&&t>=(c.MoonCut?4.9f:5.5f))
                lit=false;
            if(lit){
                // An interrupted trailing object can survive for a tick.
                // Never rewind a stroke already in its recovery.
                if(!tracked||t>=lastContact-.005f)lastContact=t;
                tracked=true;
            }else if(tracked){
                // Keep the hand moving at the last phase when the light
                // disappears. Do not jump back to an earlier body cell.
                lastContact+=Math.Max(0,delta)*c.curve.rate/c.fps;
                if(lastContact>=c.curve.lit-.28f)lastContact=Math.Max(c.curve.lit,lastContact);
            }
            if(tracked)g.Stamp(lastContact);
            return lit;
        }
        static bool Active(PolygonCollider2D p){return p&&p.enabled&&p.gameObject.activeInHierarchy;}
        static bool Valid(Vector2 v){return v.x>.5f&&v.x<1.9f&&v.y>.5f&&v.y<1.9f;}
        // Hunter charge has two independent damage children. Measure in
        // crest space, never in world space where facing would swap signs.
        float Extent(PolygonCollider2D p,float reference){
            if(!Active(p)||p.pathCount==0||reference<=0)return 0;
            var matrix=carrier.transform.worldToLocalMatrix*p.transform.localToWorldMatrix;
            points.Clear();p.GetPath(0,points);
            Vector2 offset=p.offset;float x=0;
            for(int i=0;i<points.Count;i++)x=Mathf.Min(x,matrix.MultiplyPoint3x4(points[i]+offset).x);
            return -64*x/reference;
        }
        public Reach Read(Clip clip,float body,bool gameplay){
            Reach a=new Reach();
            if(clip.route==0||clip.Family!=equipped&&!(equipped==Crest.Rage&&clip.crest==Crest.Beast))return a;
            if(bound!=clip||!tool)Bind(clip);
            if(tool&&clip.route==9&&(equipped==Crest.Hunter||clip.Expansion)){
                V refSize=clip.curve.parts;
                float first=Extent(shape,refSize.x),last=Extent(second,refSize.y);
                float k=clip.Expansion?Mathf.Max(first,last):body>=6.5f&&last>0?last:first>0?first:last;
                if(k>.55f&&k<1.55f)a.axes.x=k-1;
                return a;
            }
            bool lit=tool&&gameplay&&clip.curve!=null&&TimeStroke(clip,body,ref a);
            if(clip.MoonCut&&tracked&&!lit){
                // An interrupted projectile may vanish before the hand
                // completes the arc. Release the last measured extension
                // on the cut's own clock rather than dropping it in a frame.
                a.axes=launchAxes;
                a.shift=MoonArc.LaunchShift(clip.route,a.time,launchDelta);
                return a;
            }
            // The rend FX travels away from its owner. Its cell controls
            // timing, but the retracting hand is never translated by the FX.
            if(clip.Rip)return a;
            if(lit&&clip.route==9&&equipped==Crest.Reaper){
                var p=tool.transform.localPosition;
                V diff=new V(clip.position.x-p.x,clip.position.y-p.y);
                if(diff.Mag<3)a.shift=diff*64;
            }else if(tool&&(Active(shape)||lit)){
                var s=tool.transform.localScale;var p=tool.transform.localPosition;
                if(clip.MoonCut&&tool.transform.parent!=carrier.transform)
                    p=carrier.transform.InverseTransformPoint(tool.transform.position);
                var k=new Vector2(s.x/clip.scale.x,s.y/clip.scale.y);
                if(Valid(k))a.axes=new V(k.x-1f,k.y-1f);
                var d=new V(clip.position.x-p.x,clip.position.y-p.y);
                if(equipped==Crest.Witch&&(clip.route==7||clip.route==8)&&tool.transform.parent){
                    Vector3 axis=tool.transform.parent.localScale;
                    d=new V(d.x*axis.x,d.y*axis.y);
                }
                if(clip.crest==Crest.Shaman){
                    if(clip.MoonCut&&lit){launchDelta=d*64f;launchAxes=a.axes;}
                    if(lit)a.shift=MoonArc.LaunchShift(clip.route,a.time,d*64f);
                }else if(clip.wheel==null&&d.x*d.x+d.y*d.y<1)a.shift=d*64f;
            }else if(gameplay&&clip.longNeedle){
                var longNeedle=GlobalSettings.Gameplay.LongNeedleTool;
                if(longNeedle&&longNeedle.IsEquipped){
                    Vector2 k=GlobalSettings.Gameplay.LongNeedleMultiplier;
                    if(clip.wheel!=null)a.axes=new V(.1f,.1f);
                    else if(clip.curve!=null&&clip.curve.needle.x>0)
                        a.axes=clip.curve.needle-new V(1,1);
                    else if(Valid(k))a.axes=clip.route==3?new V(k.y-1,k.x-1):new V(k.x-1,k.y-1);
                }
            }
            return a;
        }
    }
}
