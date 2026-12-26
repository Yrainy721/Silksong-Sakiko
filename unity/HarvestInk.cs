using System;
using UnityEngine;

namespace Sakiko.Live {
    internal sealed partial class StrikeArt {
        // The bridge sends attack families, not animation indices. In
        // particular, Scythe's SlashAlt is route 1 and its Slash is route 2.
        const int gilt=0xffb645, honey=0xffdd83, amethyst=0x9872dc;
        int goldStroke, goldId, contactId;
        internal int GoldArcFrame=-1;
        void ResetHarvest(){
            goldStroke=goldId=contactId=0;GoldArcFrame=-1;
        }
        static int HarvestFamily(int route){
            return route==1||route==2?1:route==3?2:route==4||route==5||route==13?3:route==9?4:0;
        }
        void ReadyEdge(HarvestCue f,V h,V p,float pulse){
            V delta=p-h;
            if(delta.Mag<26)return;
            V d=Unit(delta),side=Across(d);
            float k=maskScale;
            float t=f.reserved?1:M.Sat(f.readyTime/.31f);
            float fire=1-M.Smooth(t),head=M.Smooth(t);
            Glint(h+d*(5*k),(7+2*pulse+12*fire)*k,13+23*t,gold,.72f+.23f*fire);
            // Split the blade highlight so only the part behind a hand or
            // the face recedes. A held opener keeps the rim, never re-ignites.
            V prior=h+d*(7*k);
            for(int i=1;i<=12;i++){
                float a=i/12f;
                V point=V.Mix(h,p,a);
                float light=M.Sat(1-Math.Abs(head-a)*5);
                Filament(prior,point,k*(1.65f+2*light*fire),honey,.46f+.16f*pulse+.37f*light*fire);
                prior=point;
            }
            if(t<1)Glint(h+delta*head,(12+8*fire)*k,27+51*t,champagne,1-M.Smooth((t-.72f)/.28f));
            if(f.bonus!=0)return;
            for(int j=0;j<2;j++){
                float age=M.Wrap(Time.time*.79f+.5f*j);
                float glow=M.Sat(1-Math.Abs(age-.24f)*4.1f);
                if(glow<=0)continue;
                V place=h+delta*(.34f+j*.38f)+side*(k*age*(j==0?22:-24))+new V(0,-age*24*k);
                trail.Facet(place,d*(3.8f*k),1.8f*k,pearl,gold,.69f*glow);
            }
        }
        void GoldSwing(Input u,V h,V tip,ref float pressure){
            HarvestCue f=u.score;
            int family=HarvestFamily(path);
            if(family==0)return;
            // Latch through contact, hitstop and the short follow-through,
            // never into a new attack. No range multiplier here: CrestWeapons
            // already samples the live Longclaw and Harvest transform.
            if(f.bonus==family&&f.bonusId!=0){
                if(goldStroke!=0&&goldId!=f.bonusId){travel=0;runCount=0;}
                goldId=f.bonusId;goldStroke=family;
                life=family==4?.205f:family==2?.15f:family==3?.163f:.182f;
            }
            if(goldStroke!=family||(tip-h).Mag<26)return;
            // The recovery cells return the wrist to ready. Leave the wake
            // in the room instead of tracing a second slash back to the hip.
            var curve=u.clip.curve;
            if(curve!=null&&curve.lit>0){
                float tick=u.gear.timed?u.gear.time:curve.BodyTime(u.clip,u.frame);
                pressure*=1-M.Smooth((tick-curve.lit)/.31f);
            }
            float weight=M.Smooth(pressure/.67f);
            V dir=Unit(tip-h);
            if(family==1&&(weight>.01f||runCount>1||f.available))GoldArcFrame=Time.frameCount;
            float k=maskScale;
            float gain=family==4?1.3f:1;
            // A short bevel is visible even on the first active sample and
            // on straight drops, where adjacent tip samples may coincide.
            V root=V.Mix(h,tip,.53f);
            Filament(root,tip,3.4f*k*gain,honey,.87f*weight);
            Glint(tip-dir*(5*k),k*(6+12*weight)*gain,dir.Bearing+28,gold,weight);
        }
        void HarvestSeam(Edge a,Edge b){
            bool heavy=goldStroke==4,ascending=goldStroke==2,falling=goldStroke==3;
            // All widths are inward from the sampled blade. Only the narrow
            // rim crosses the foreground, and only outside the face and hands.
            Seam(a,b,0,1,lilac,amethyst,.81f,.035f);
            Seam(a,b,.015f,.29f,pearl,champagne,1,.39f);
            Seam(a,b,0,.094f,gilt,honey,.99f,.89f);
            float x=M.Sat(a.age/life),y=M.Sat(b.age/life);
            float ax=4*x*(1-x),by=4*y*(1-y);
            float rim=ascending?.55f:falling?.78f:.66f;
            float bend=falling?.39f:ascending?.14f:.26f;
            trail.Band(a.At(rim-bend*ax),b.At(rim-bend*by),b.At(rim+.04f),a.At(rim+.04f),
                       heavy?champagne:pearl,iris,.89f*a.alpha*ax,.89f*b.alpha*by,.15f);
            Glaze(a,b,.22f,.093f,142,.84f);
            if(heavy){
                Seam(a,b,.67f,.81f,pearl,lilac,.91f,.24f);
                Glaze(a,b,.80f,.061f,97,.98f);
                // Broken inlay along the inner blade; fixed to distance so
                // a frame of hitstop cannot move a fracture.
                float i=M.Wrap(a.distance/71),j=M.Wrap(b.distance/71);
                if(i>=j&&i<.78f)trail.Thread(a.At(.48f+.33f*i),b.At(.48f+.33f*j),
                    1.7f*maskScale,honey,.88f*Math.Min(a.alpha,b.alpha));
            }
            float shine=Math.Min(a.alpha,b.alpha);
            Filament(a.At(.058f),b.At(.058f),1.9f*maskScale,champagne,.91f*shine);
            float gap=(ascending?44:heavy?51:68)*maskScale;
            int id=(int)(a.distance/gap);
            if(id<=0||b.distance>=id*gap)return;
            V along=Unit(a.tip-b.tip),at=a.At(.35f);
            if(ascending)at+=new V(0,-x*28*maskScale);
            if(falling)at+=new V((id%2==0?1:-1)*14*x*maskScale,-5*x*maskScale);
            V axis=ascending?Unit(along+new V(0,-1.3f)):along;
            trail.Facet(at,axis*((heavy?11:7)*maskScale),2.3f*maskScale,pearl,gilt,.94f*shine);
            if(id%3==1)Glint(at,6*maskScale,29+39*x,honey,shine);
        }
        void GoldContact(HarvestCue f){
            if(f.contactId==0||f.contactTime<0)return;
            if(f.contactTime>.085f&&(f.bonusId!=f.contactId||contactId!=f.contactId))return;
            int keep=0;
            bool primary=contactId!=f.contactId;
            V point=f.contactPoint,tangent=new V();
            float nearest=Single.MaxValue;
            // Reuse the skin's precise damage sample where available. The
            // mod confirms once per attack, even if several hurtboxes fired.
            for(int i=0;i<hitCount;i++){
                Burst b=bursts[i];
                if(b.fresh&&b.harvest==0&&HarvestFamily(b.route)==f.contact){
                    float distance=(b.origin-f.contactPoint).Mag;
                    if(primary&&distance<nearest){
                        nearest=distance;point=b.origin;tangent=b.stroke;
                    }
                    continue;
                }
                bursts[keep++]=b;
            }
            hitCount=keep;
            if(!primary||keep==bursts.Length||(point-center).Mag>604)return;
            contactId=f.contactId;
            if(runCount>1&&goldId==contactId&&goldStroke==f.contact){
                V move=run[0].tip-run[1].tip;
                if(move.Mag>3)tangent=Unit(move);
            }
            if(tangent.Mag<.5f)tangent=Unit(new V(f.contactFace,f.contact==2?-1:f.contact==3?1:.42f));
            bursts[hitCount++]=new Burst{origin=point,stroke=tangent,direction=new V(f.contactFace,0),
                harvest=f.contact,charged=f.contact==4,life=f.contact==4?.236f:.19f,age=f.contactTime,fresh=true};
        }
        void HarvestImpact(Burst b,float t,float away,float alpha,float flash){
            V p=b.origin,d=b.stroke;
            float k=maskScale*(b.charged?1.26f:1);
            V blade=d*((28+25*away)*k);
            trail.Facet(p,blade,6*flash*k,pearl,gilt,.96f*flash);
            Filament(p-blade,p+blade,2.6f*k,hotSteel,flash);
            Glint(p,(15+21*flash)*k,d.Bearing+18,honey,alpha);
            Glint(p,19*k,d.Bearing+57,pearl,flash);
            for(int i=0;i<(b.charged?10:7);i++){
                float s=M.Wrap(i*.618034f+.14f);
                V ray=V.Ray(d.Bearing+(i%2==0?0:180)+(s-.5f)*88,1);
                if(b.harvest==2)ray=V.Ray(-90+(s-.5f)*139,1);
                if(b.harvest==3)ray=V.Ray((i%2==0?0:180)+(s-.5f)*76,1);
                V at=p+ray*((9+away*(26+32*s))*k)+new V(0,12*t*t*k);
                V axis=V.Ray(ray.Bearing+43*t,(4+6*s)*(1-.57f*t)*k);
                StrikeInk ink=InFront(at-axis,at+axis,4*k)>.6f?sparks:trail;
                ink.Facet(at,axis,(2+1.8f*s)*k,pearl,i%3==0?lilac:gilt,.95f*alpha);
            }
        }
    }
}
