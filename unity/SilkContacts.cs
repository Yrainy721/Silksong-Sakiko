using System;
using UnityEngine;

namespace Sakiko.Live {
    internal sealed partial class SilkArt {
        struct Contact {
            public V point,direction;
            public float age;
            public int id;
            public bool storm;
        }
        readonly Contact[] hits=new Contact[8];
        int count;

        // These are observations, never collision or damage callbacks we
        // initiate. An error here must not affect other game listeners.
        void StormHit(GameObject target){
            if(casting&&sphereDamage)SakikoMotion.ObserveHit(target);
            try{if(casting&&sphereDamage)Mark(target,true);}
            catch(Exception e){fault=e;}
        }
        void SpearHit(GameObject target){
            if(throwing&&spearDamage)SakikoMotion.ObserveHit(target);
            try{if(throwing&&spearDamage)Mark(target,false);}
            catch(Exception e){fault=e;}
        }
        void Mark(GameObject target,bool storm){
            if(fault!=null||!live||!target||!root||!root.gameObject.activeInHierarchy||count>=hits.Length)return;
            int id=target.GetInstanceID(),simultaneous=0;
            for(int i=0;i<count;i++){
                if(hits[i].id==id&&hits[i].age<(storm?.10f:.061f))return;
                if(hits[i].age<.029f)simultaneous++;
            }
            if(simultaneous>=3)return;
            V origin=Room(root.position);
            V point=Room(target.transform.position);
            var surface=target.GetComponent<Collider2D>();
            if(surface&&surface.enabled&&surface.gameObject.activeInHierarchy){
                V from=origin;
                if(!storm&&tracking){
                    V edge=tip-heel;
                    V to=Room(surface.bounds.center)-heel;
                    float t=(edge.x*to.x+edge.y*to.y)/Math.Max(1,edge.x*edge.x+edge.y*edge.y);
                    from=heel+edge*M.Clamp(t,.18f,1);
                }
                Vector2 at=surface.ClosestPoint(new Vector2(from.x/64,-from.y/64));
                point=new V(64*at.x,-64*at.y);
            }
            if(!((point-origin).Mag<(storm?960:2048)))return;
            V direction=Axis(storm||!tracking?point-origin:tip-heel);
            if(direction.Mag<.5f)direction=new V(1,0);
            hits[count++]=new Contact{point=point,direction=direction,storm=storm,id=id};
        }
        void StormContact(Contact b,float t,float fade,float spread){
            V radial=b.direction,along=Across(radial),at=b.point;
            // A second sweep should leave enough room to see the enemy.
            // Keep repeated hits short and shear them off along a tangent.
            V cut=Axis(along+radial*.36f);
            float snap=fade*(1-M.Smooth(t/.56f));
            sparks.Facet(at,cut*(unit*(35-15*t)),(7-4*t)*unit,Ice,Champagne,fade);
            sparks.Facet(at,radial*(unit*(12+14*spread)),unit*2.1f,Gold,Wine,snap);
            sparks.Star(at,(21-15*t)*unit,cut.Bearing,Gold,fade);
            for(int i=0;i<5;i++){
                float seed=M.Wrap(i*.618f+.16f);
                V dir=Axis(along*(i%2==0?1:-1)+radial*(seed*1.6f-.36f));
                V pos=at+dir*((5+spread*(17+seed*25))*unit);
                sparks.Facet(pos,dir*((4+6*seed)*(1-.66f*t)*unit),unit*(2+seed),
                             i==1?Gold:Ice,i==3?Wine:Champagne,fade*FaceClear(pos));
            }
        }
        void PierceContact(Contact b,float t,float fade,float spread){
            V x=b.direction,y=Across(x),p=b.point;
            // Only the damage event can produce the amber axial flash.
            // It fades well before the outer splinters run out of travel.
            float snap=fade*(1-M.Smooth(t/.51f));
            V h=p+x*(unit*spread*17);
            sparks.Facet(h,x*((49+spread*36)*unit),unit*13,Gold,Lilac,snap*.65f);
            sparks.Facet(h,x*((43+spread*31)*unit),unit*3.45f,Ice,Gold,snap);
            sparks.Star(p,(24-16*t)*unit,x.Bearing+28,Gold,fade);
            // The point hits first. The shear and gilded fragments break
            // away a few cells later instead of collapsing into one blob.
            float split=M.Sat((t-.09f)/.74f);
            float flash=fade*M.Wave(.5f*split);
            V shear=Axis(y-x*.42f);
            sparks.Facet(p,shear*((16+35*split)*unit),unit*3.4f,Ice,Gold,flash*.94f);
            sparks.Facet(p,shear*((14+29*split)*unit),unit*9,Pearl,Lilac,flash*.38f);
            for(int j=0;j<8;j++){
                float seed=M.Wrap(.31f+j*.618034f);
                V dir=Axis(x*(j>=6?-.74f:1)+y*((j%2==0?1:-1)*(.17f+seed*1.33f)));
                float progress=M.Sat((t-.24f*seed)/(1-.24f*seed));
                float travel=progress*(2-progress);
                V pos=p+dir*((7+travel*(31+seed*39))*unit)+y*(progress*progress*11*unit);
                V ray=dir*((6+10*seed)*(1-.69f*progress)*unit);
                float a=(1-M.Smooth(progress))*M.Smooth(progress/.12f)*FaceClear(pos);
                sparks.Facet(pos,ray,unit*(1.78f+2.1f*seed),j%3==1?Gold:Ice,j%3==1?Pearl:Gold,a);
                if(j==1||j==4)sparks.Star(pos,unit*5.7f,dir.Bearing,Gold,a*.72f);
            }
        }
        void DrawContacts(float dt){
            for(int i=count-1;i>=0;i--){
                Contact b=hits[i];
                float t=b.age/(b.storm?.138f:.178f);
                if(t>=1){hits[i]=hits[--count];continue;}
                float fade=(1-M.Smooth(t))*M.Mix(.18f,1,FaceClear(b.point));
                float spread=1-(1-t)*(1-t);
                if(b.storm)StormContact(b,t,fade,spread);
                else PierceContact(b,t,fade,spread);
                hits[i].age+=dt;
            }
        }
    }
}
