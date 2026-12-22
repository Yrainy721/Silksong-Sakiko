using System;
using UnityEngine;

namespace Sakiko.Live {
    internal sealed partial class DuelArt {
        // The two thin SpriteRenderers are different from the two body
        // frames. Their padding, aspect and PPU change on successive keys.
        sealed class Ribbon {
            internal SpriteRenderer art;
            Sprite last;
            Vector3 from,to;
            Color own,prior;
            bool dyed,known;
            void Register(Sprite image){
                last=image;known=true;
                // Extents of the bright seam relative to the sprite pivot,
                // in its original untrimmed rectangle (local +Y up).
                switch(image.name){
                    case "Hornet_parry_stab_cross_slash0001":from=new Vector3(-391,-1,0);to=new Vector3(254,-28,0);break;
                    case "Hornet_parry_stab_cross_slash0002":from=new Vector3(-428,-5,0);to=new Vector3(-61,-17,0);break;
                    case "Hornet_parry_stab_cross_slash0004":from=new Vector3(-500,6,0);to=new Vector3(-41,-33,0);break;
                    case "Hornet_parry_stab_cross_slash0005":from=new Vector3(-413,-10,0);to=new Vector3(-62,-33,0);break;
                    default:known=false;return;
                }
                if(image.pixelsPerUnit<=0||Math.Abs(image.rect.width-1024)>1){known=false;return;}
                from/=image.pixelsPerUnit;to/=image.pixelsPerUnit;
            }
            internal void Restore(){
                if(dyed&&art&&art.color==own)art.color=prior;
                dyed=false;
            }
            internal bool Endpoints(out V a,out V b){
                a=b=new V();
                if(!art||!art.enabled||art.forceRenderingOff||!art.gameObject.activeInHierarchy||!art.sprite||art.color.a<=0)return false;
                if(last!=art.sprite)Register(art.sprite);
                if(!known)return false;
                Vector3 p=from,q=to;
                if(art.flipX){p.x=-p.x;q.x=-q.x;}
                if(art.flipY){p.y=-p.y;q.y=-q.y;}
                a=Room(art.transform.TransformPoint(p));b=Room(art.transform.TransformPoint(q));
                return true;
            }
            internal void Tint(bool zap){
                if(!dyed||art.color!=own)prior=art.color;
                own=zap?new Color(1f,.87f,.78f,prior.a*.65f):new Color(.81f,.75f,1f,prior.a*.66f);
                art.color=own;dyed=true;
            }
        }
        sealed class CrossRig {
            static readonly int slash=Animator.StringToHash("Cross Slash");
            internal Animator anim;
            internal readonly Wire hit;
            internal readonly bool zap;
            internal readonly Ribbon first=new Ribbon(),second=new Ribbon();
            SpriteRenderer character;
            Transform haze;
            internal CrossRig(bool charge){
                zap=charge;hit=new Wire(charge?Source.Charged:Source.Cross);
            }
            internal bool Playing {
                get{return anim&&anim.isActiveAndEnabled&&anim.isInitialized&&anim.layerCount>0&&
                           anim.GetCurrentAnimatorStateInfo(0).shortNameHash==slash;}
            }
            internal float Cell {
                get{return M.Sat(anim.GetCurrentAnimatorStateInfo(0).normalizedTime)*15;}
            }
            internal V Origin {
                get{return Room(haze?haze.position:anim.transform.TransformPoint(new Vector3(-5.08f,.37f,0)));}
            }
            internal V Right {
                get{return Axis(Room(anim.transform.TransformVector(Vector3.right)));}
            }
            internal V Face(){
                if(!character||!character.enabled||!character.sprite)return Origin+new V(0,-4096);
                Sprite p=character.sprite;
                if(Math.Abs(p.rect.width-1637)>1||p.pixelsPerUnit<1)return Room(character.transform.position);
                float x=Cell<7?902:826,y=Cell<7?182:165;
                Vector3 loc=new Vector3((x-p.pivot.x)*(character.flipX?-1:1),
                    (p.rect.height-y-p.pivot.y)*(character.flipY?-1:1),0);
                return Room(character.transform.TransformPoint(loc/p.pixelsPerUnit));
            }
            internal void Attach(DuelArt parent,Animator a){
                if(!a||anim==a)return;
                Release();
                anim=a;Transform t=a.transform;
                character=Part<SpriteRenderer>(t,"Hornet_character");
                first.art=Part<SpriteRenderer>(t,"Hornet_art");second.art=Part<SpriteRenderer>(t,"Hornet_art2");
                haze=t.Find("haze2");
                hit.Listen(parent,Part<DamageEnemies>(t,"Enemy_Damager"));
            }
            internal void Restore(){first.Restore();second.Restore();}
            internal void Release(){
                Restore();hit.Detach();anim=null;character=null;first.art=second.art=null;haze=null;
            }
        }
        readonly CrossRig regular=new CrossRig(false),charged=new CrossRig(true);
        readonly Wire dash=new Wire(Source.Dash),dart=new Wire(Source.Dart);
        void BindCross(){
            var fsm=owner.silkSpecialFSM;
            if(fsm&&fsm.FsmVariables!=null){
                var a=fsm.FsmVariables.FindFsmGameObject("Parry Cross Slash Animator");
                var b=fsm.FsmVariables.FindFsmGameObject("Parry Cross Slash Zap Animator");
                if(a!=null&&a.Value)regular.Attach(this,a.Value.GetComponent<Animator>());
                if(b!=null&&b.Value)charged.Attach(this,b.Value.GetComponent<Animator>());
            }
            // Some hero instances initialise the children a frame later.
            // Limit fallback discovery to this hero and to skill entry.
            if(regular.anim&&charged.anim)return;
            foreach(var a in owner.GetComponentsInChildren<Animator>(true)){
                if(!a||!a.runtimeAnimatorController)continue;
                switch(a.runtimeAnimatorController.name){
                    case "Hornet_parry_stab_cross_slash0003":regular.Attach(this,a);break;
                    case "Hornet_parry_stab_cross_slash_zap":charged.Attach(this,a);break;
                }
            }
        }
    }
}
