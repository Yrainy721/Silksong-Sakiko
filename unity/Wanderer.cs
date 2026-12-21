using System;
using UnityEngine;
namespace Sakiko.Live {
    internal sealed class Wanderer {
        GameObject carrier,tool;
        HeroController.ConfigGroup group;
        PolygonCollider2D shape;
        tk2dSpriteAnimator light;
        MeshRenderer surface;
        tk2dSprite stripe;
        bool tracked;
        float lastBody,lastContact;
        int key;
        public bool Match(HeroController.ConfigGroup next){
            if(next==null||!next.ActiveRoot)return false;
            if(!ReferenceEquals(next,group)||carrier!=next.ActiveRoot){
                carrier=next.ActiveRoot;group=next;
                ClearStroke();
                supported=carrier.name=="Wanderer";
            }
            return supported;
        }
        bool supported;
        void ClearStroke(){
            light=null;surface=null;stripe=null;tracked=false;
            tool=null;shape=null;key=0;
        }
        public void Reset(){carrier=null;group=null;supported=false;ClearStroke();}
        void Bind(int route){
            switch(route){
                case 1:tool=group.NormalSlashObject;break;
                case 2:tool=group.AlternateSlashObject;break;
                case 3:tool=group.UpSlashObject;break;
                case 4:tool=group.DownSlashObject;break;
                case 5:tool=group.AltDownSlashObject;break;
                case 6:tool=group.WallSlashObject;break;
                case 7:tool=group.DashStab;break;
                case 8:tool=group.DashStabAlt;break;
                case 9:tool=group.ChargeSlash;break;
                case 10:var stab=carrier.transform.Find("RecoilStab");tool=stab?stab.gameObject:null;break;
                default:tool=null;break;
            }
            shape=tool?tool.GetComponent<PolygonCollider2D>():null;key=route;
            bool curved=tool&&(route==3||route==7||route==8);
            light=curved?tool.GetComponent<tk2dSpriteAnimator>():null;
            surface=curved?tool.GetComponent<MeshRenderer>():null;
            stripe=curved?tool.GetComponent<tk2dSprite>():null;
            tracked=false;
        }
        // NailSlash runs its own clip, sometimes at a different speed. Read
        // the renderer that owns the visible stripe, never restart its clock.
        // Only the visual pose is sampled here. The player has a separate
        // animator that retains ownership of attacks, events and movement.
        public float OnTrail(Clip c,float body){
            if(!c.Directed||key!=c.route||!light||!surface||!stripe){
                tracked=false;return body;
            }
            float delta=body-lastBody;
            if(delta<-.005f)tracked=false;
            lastBody=body;
            bool up=c.route==3;
            var fx=light.CurrentClip;
            if(surface.enabled&&!surface.forceRenderingOff&&surface.gameObject.activeInHierarchy&&
               fx!=null&&fx.frames!=null&&fx.frames.Length>=3&&
               (up?fx.name=="SlashEffect":fx.name=="DashStabEffect"||fx.name=="DashStab_Glow")){
                int cell=light.CurrentFrame;
                if(cell>=0&&cell<3&&fx.frames[cell]!=null&&
                    stripe.spriteId==fx.frames[cell].spriteId&&stripe.Collection==fx.frames[cell].spriteCollection){
                    float rate=light.ClipFps>0?light.ClipFps:fx.fps;
                    float time=light.ClipTimeSeconds*rate;
                    if(time>=0&&time<32){
                        // The sprite wins when a hold advances time but not
                        // the rendered cell. Stay inside this specific band.
                        time=cell+M.Clamp(time-cell,0,.9999f);
                        tracked=true;
                        lastContact=up?time:2+time*c.fps/25f;
                        return lastContact;
                    }
                }
            }
            if(!tracked)return body;
            // The first dark tick starts recovery. A slowed or accelerated
            // flash must never send the pose back to the wind-up.
            float release=up?3:2+3*c.fps/25f;
            if(lastContact<release)lastContact=release;
            else lastContact+=Math.Max(0,delta);
            return Math.Min(c.Count,lastContact);
        }
        static bool Valid(Vector2 v){return v.x>.5f&&v.x<1.9f&&v.y>.5f&&v.y<1.9f;}
        public Reach Read(Clip clip,bool gameplay){
            Reach a=new Reach();
            if(!supported||clip.route==0)return a;
            if(key!=clip.route||!tool)Bind(clip.route);
            if(tool&&shape&&shape.enabled&&tool.activeInHierarchy){
                var s=tool.transform.localScale;var p=tool.transform.localPosition;
                var k=new Vector2(s.x/clip.scale.x,s.y/clip.scale.y);
                if(Valid(k))a.axes=new V(k.x-1f,k.y-1f);
                var d=new V(clip.position.x-p.x,clip.position.y-p.y);
                if(d.x*d.x+d.y*d.y<1)a.shift=d*64f;
            }else if(gameplay&&clip.longNeedle){
                var longNeedle=GlobalSettings.Gameplay.LongNeedleTool;
                if(longNeedle&&longNeedle.IsEquipped){
                    Vector2 k=GlobalSettings.Gameplay.LongNeedleMultiplier;
                    if(Valid(k))a.axes=clip.route==3?new V(k.y-1,k.x-1):new V(k.x-1,k.y-1);
                }
            }
            return a;
        }
    }
}
