using System;
using System.Collections.Generic;
using UnityEngine;

namespace Sakiko.Live {
    internal sealed partial class StrikeArt {
        const int arctic=0x9befff,deepBlue=0x695bd6;
        sealed class Disc {
            internal int route;
            internal tk2dSprite sprite;
            internal tk2dSpriteAnimator clock;
            internal MeshRenderer view;
            internal bool Live {get{return view&&view.enabled&&view.gameObject.activeInHierarchy&&
                !view.forceRenderingOff&&sprite&&clock&&sprite.VertexColor.a>0;}}
            internal bool Read(out float t){
                t=0;
                var clip=clock.CurrentClip;
                if(clip==null||clip.frames==null)return false;
                string id=clip.name;
                if(id!="SlashEffect"&&id!="SlashEffect_Glow"&&id!="DownSlashEffect"&&
                   id!="DownSlashEffect_Glow"&&id!="SlashEffect Dash"&&id!="SlashEffect Dash_Glow"&&
                   id!="DashStab_Glow")return false;
                int cell=clock.CurrentFrame;
                if(cell<(route==4?0:2)||cell>=clip.frames.Length||cell>=(route==4?6:route==7?11:10))return false;
                var frame=clip.frames[cell];
                if(frame==null||sprite.spriteId!=frame.spriteId||sprite.Collection!=frame.spriteCollection)return false;
                float at=clock.ClipTimeSeconds*(clock.ClipFps>0?clock.ClipFps:clip.fps);
                if(!(at>=0&&at<64))return false;
                t=M.Clamp(at,cell,cell+.9999f);return true;
            }
        }
        readonly List<Disc> discs=new List<Disc>(6);
        SpriteRenderer largeMoon;
        Animator largeClock;
        void AddMoon(GameObject node,int route){
            if(!node)return;
            Watch(node,route,false);
            var d=new Disc{route=route,sprite=node.GetComponent<tk2dSprite>(),
                clock=node.GetComponent<tk2dSpriteAnimator>(),view=node.GetComponent<MeshRenderer>()};
            if(d.sprite&&d.clock&&d.view)discs.Add(d);
        }
        bool ChargeVisible(){
            return largeMoon&&largeMoon.enabled&&!largeMoon.forceRenderingOff&&largeMoon.gameObject.activeInHierarchy&&
                largeMoon.sprite&&largeMoon.color.a>.01f;
        }
        bool MoonVisible(){
            if(ChargeVisible())return true;
            for(int j=0;j<discs.Count;j++)if(discs[j].Live)return true;
            return false;
        }
        struct Orbit {
            internal V pivot,x,y;
            internal V At(V p){return pivot+x*p.x+y*p.y;}
            internal Orbit(Transform source,float sx,float sy){
                Matrix4x4 m=source.localToWorldMatrix;
                pivot=Room(m.MultiplyPoint3x4(Vector3.zero));
                x=new V(-m.m00*sx,m.m10*sx);y=new V(-m.m01*sy,m.m11*sy);
            }
        }
        // Read each actual travelling emitter even after the hero has landed,
        // turned or started a new attack. Its world matrix already includes
        // the 60 degree tilt, local alternate flip, travel, and needle scale.
        void DrawMoons(){
            for(int i=0;i<discs.Count;i++){
                Disc d=discs[i];float t;
                if(!d.Live||!d.Read(out t))continue;
                Vector3 sc=d.sprite.scale;
                Orbit o=new Orbit(d.sprite.transform,sc.x,sc.y);
                float alpha=d.sprite.VertexColor.a/255f;
                if(d.route==7){DashRay(o,t,alpha);continue;}
                bool down=d.route==4;
                float progress=M.Sat((t-(down?0:2))/(down?6:8));
                float erosion=MoonArc.Erosion(d.route,t);
                float fade=1-M.Smooth((t-(down?3.12f:7.05f))/(down?1.96f:2.02f));
                float follow=d.route==1||d.route==2?MoonArc.Phase(d.route,t):-1;
                if(fade>.01f)Crescent(o,erosion,progress,alpha*fade,false,follow);
            }
            if(!ChargeVisible())return;
            // The charged cut has a wider asymmetric blade and a separate
            // Animator, never the normal 40 fps clock.
            float u=.38f;
            if(largeClock&&largeClock.isActiveAndEnabled&&largeClock.isInitialized&&largeClock.layerCount>0){
                u=largeClock.GetCurrentAnimatorStateInfo(0).normalizedTime;
                if(!(u>=0&&u<1))return;
            }
            var box=largeMoon.sprite.bounds;
            if(box.size.x<.3f||box.size.y<.3f)return;
            Orbit heavy=new Orbit(largeMoon.transform,largeMoon.flipX?-1:1,largeMoon.flipY?-1:1);
            float light=largeMoon.color.a*M.Smooth((u+.024f)/.16f)*(1-M.Smooth((u-.61f)/.34f));
            if(light>.01f)Crescent(heavy,0,u,light,true);
        }
        static V MoonPoint(float s,float erosion,bool large){
            if(!large)return MoonArc.Lip(s,erosion);
            // Charged arc spans the two horns of the wide outer envelope.
            float u=1-s;
            return new V(-28,-158)*(u*u*u)+new V(216,-181)*(3*u*u*s)+
                   new V(253,75)*(3*u*s*s)+new V(-44,126)*(s*s*s);
        }
        void Crescent(Orbit o,float erosion,float time,float light,bool large,float phase=-1){
            int n=large?26:21;
            float k=large?1.4f:1;
            float trim=M.Smooth((time-.53f)/.36f);
            float start=.013f+.25f*trim,stop=.993f-.10f*trim;
            V prev=new V(),inside=new V(),seam=new V(),thread=new V();
            float prevAlpha=0;
            for(int i=0;i<=n;i++){
                float u=(float)i/n,s=M.Mix(start,stop,u);
                float bell=4*u*(1-u);
                V point=MoonPoint(s,erosion,large);
                V tangent=Unit(MoonPoint(s+.005f,erosion,large)-MoonPoint(s-.005f,erosion,large));
                V normal=Across(tangent);
                V rim=o.At(point),lip=o.At(point+normal*((1.05f+2.55f*bell)*k));
                V depth=o.At(point+normal*((13+11*bell)*bell*k));
                V inner=o.At(point+normal*((6+15*bell+2.5f*M.Wave(.9f*u-time))*k));
                float alpha=light*M.Smooth(bell*2.2f)*(.61f+.39f*bell);
                if(i!=0){
                    // Most colour sits in the rear pass. Only a narrow
                    // bevel and travelling highlights come over the player.
                    trail.Band(prev,rim,depth,inside,arctic,deepBlue,.67f*prevAlpha,.67f*alpha,.032f);
                    trail.Band(prev,rim,lip,seam,pearl,arctic,.88f*prevAlpha,.88f*alpha,.56f);
                    float clear=InFront(prev,rim,4*k);
                    if(clear>.01f)sparks.Band(prev,rim,lip,seam,pearl,ice,prevAlpha*clear,alpha*clear,.36f);
                    if(s>.19f&&s<.9f)trail.Thread(thread,inner,1.42f*k,lilac,alpha*.75f);
                    if(s>.50f&&s<.78f&&clear>.01f)sparks.Thread(prev,rim,1.24f*k,champagne,alpha*clear*.92f);
                }
                prev=rim;seam=lip;inside=depth;thread=inner;prevAlpha=alpha;
            }
            float peak=phase>=0?phase:M.Mix(.29f,.83f,M.Smooth(time*1.24f));
            V focus=o.At(MoonPoint(peak,erosion,large));
            float glint=light*(1-M.Smooth((time-.59f)/.28f))*InFront(focus,focus,10*k);
            if(phase>=0)glint*=1-M.Smooth((time-.34f)/.07f);
            sparks.Star(focus,k*(8+6*M.Wave(time*.5f)),o.x.Bearing-16,pearl,.94f*glint);
            for(int j=0;j<(large?10:6);j++){
                float a=M.Wrap(.34f+j*.618034f+time*1.06f);
                float s=.15f+.72f*M.Wrap(j*.382f+.13f);
                V loc=MoonPoint(s,erosion,large);
                V drift=o.x*(-k*(11+26*a+j%3*6))+o.y*(k*(s-.5f)*a*27);
                V p=o.At(loc)+drift;
                float fade=4*a*(1-a)*light;
                trail.Facet(p,Unit(drift)*(k*(3.3f+3.1f*a)),(1.18f+.74f*a)*k,
                    j%4==0?champagne:ice,j%4==0?gold:iris,.87f*fade);
            }
        }
        void DashRay(Orbit o,float t,float light){
            // The running emitter is a spear of light, not a rotated moon.
            float front=104+42*M.Smooth((t-2.05f)/1.95f)-31*M.Smooth((t-8.1f)/1.92f);
            float len=137+136*M.Smooth((t-2)/1.84f);
            float alpha=light*(1-M.Smooth((t-7.6f)/3.13f));
            V tip=o.At(new V(front,1));
            for(int i=-1;i<=1;i+=2){
                V a=o.At(new V(front-len,i*19)),b=o.At(new V(front-58,i*8));
                trail.Band(a,b,tip,o.At(new V(front-len*.68f,i*4)),ice,deepBlue,0,.82f*alpha,.12f);
                trail.Thread(b,tip,2.1f,pearl,alpha);
                sparks.Thread(b,tip,1.5f,i>0?champagne:arctic,alpha*InFront(b,tip,2));
            }
            sparks.Facet(tip-o.x*9,o.x*14,2.7f,pearl,ice,alpha*InFront(tip-o.x*23,tip,3));
        }
    }
}
