using System;
using UnityEngine;

namespace Sakiko.Live {
    internal sealed partial class StrikeArt {
        struct Burst {
            internal V origin,direction,stroke;
            internal float age,life;
            internal int target,route;
            internal int harvest;
            internal bool quick,moon,hunt,feral,rage,spin,charged,fresh;
        }
        // A crowd may take damage from one sweep. Keep individual markers
        // at their targets, but bound the total flash and geometry budget.
        readonly Burst[] bursts=new Burst[6];
        int hitCount;
        void Contact(Wire wire,GameObject target){
            if(!target||!root||!root.activeInHierarchy||!player||!player.gameObject.activeInHierarchy||
               !wire.sensor)return;
            bool spin=wire.path==11||wire.path==12;
            int key=target.GetInstanceID();
            int sameBeat=0;
            for(int i=0;i<hitCount;i++){
                Burst b=bursts[i];
                if(spin&&b.spin&&b.age<.085f)return;
                if(b.target==key&&b.age<(spin?.15f:.047f))return;
                if(b.age<.032f)sameBeat++;
            }
            if(sameBeat>=3||hitCount==bursts.Length)return;
            V origin=Room(player.position);
            V at=Room(target.transform.position);
            // DamageEnemies supplies the target GameObject, not a world
            // intersection. Project onto the actual hurtbox nearest the
            // striking part of the blade. A dead target may have disabled it.
            var surface=target.GetComponent<Collider2D>();
            bool wave=set==Crest.Shaman;
            bool guide=!wave&&runCount>0&&run[0].age<.04f&&lastStroke!=null&&lastStroke.route==wire.path;
            if(surface&&surface.enabled&&surface.gameObject.activeInHierarchy){
                V point=origin;
                if(wave||PointArt||set==Crest.Witch&&!guide){
                    // The moon may hit after the hand has turned or landed.
                    // Use the projectile collider and the enemy surface.
                    var sensor=wire.sensor.GetComponent<Collider2D>();
                    if(sensor&&sensor.enabled&&sensor.gameObject.activeInHierarchy){
                        Vector2 near=sensor.ClosestPoint(surface.bounds.center);
                        point=new V(near.x*64,-near.y*64);
                    }else point=Room(wire.sensor.transform.position);
                }else if(guide){
                    V h=run[0].guard,v=run[0].tip-h;
                    V towards=Room(surface.bounds.center)-h;
                    float t=(v.x*towards.x+v.y*towards.y)/Math.Max(1,v.x*v.x+v.y*v.y);
                    point=h+v*M.Clamp(t,.14f,.97f);
                }
                Vector2 p=surface.ClosestPoint(new Vector2(point.x/64,-point.y/64));
                at=new V(p.x*64,-p.y*64);
            }
            if(!((at-origin).Mag<(wave?1250:604)))return;
            if(set==Crest.Seafarer&&wire.path<9){
                lastCatch=target.transform;catchAt=at;catchOrigin=Room(lastCatch.position);catchAge=0;
            }
            bool down=wire.path==4||wire.path==5||wire.path==13||spin;
            V dir=Unit(at-origin);
            if(wave){
                var tr=wire.sensor.transform;
                V axis=Room(tr.TransformVector(new Vector3(-1,0,0)));
                // Capture the outward normal, including a mirrored or
                // rotated travelling slash, before the attacker can turn.
                if(axis.Mag>.01f)dir=Unit(axis);
            }
            else if(set==Crest.Architect&&down){
                if(dir.Mag<.5f)dir=Unit(new V(face<0?-1:1,1));
            }else if(set==Crest.Seafarer&&wire.path>=18){
                if(dir.Mag<.5f)dir=new V(face<0?-1:1,0);
                dir=dir*(-1);
            }else if(down)dir=Unit(new V(dir.x*.38f,1));
            else if(wire.path==3||wire.path==17)dir=Unit(new V(dir.x*.61f,-1));
            else if(dir.Mag<.5f)dir=new V(face>=0?1:-1,0);
            bool heavy=wire.path==9||PointArt&&(wire.path>=14)||set==Crest.Witch&&wire.path==16;
            // Capture the tangent on impact. Moving or turning after a hit
            // must not flip a claw mark or rotate the lingering moon.
            V along=Unit(dir*.45f+Across(dir)*(wire.path==2?-1:1));
            if(guide&&runCount>1){
                V step=run[0].tip-run[1].tip;
                if(step.Mag>3)along=Unit(step);
            }
            bursts[hitCount++]=new Burst{
                origin=at,direction=dir,stroke=along,target=key,route=wire.path,quick=set==Crest.Wanderer,
                spin=spin,charged=heavy,moon=set==Crest.Reaper,hunt=set==Crest.Hunter,
                feral=set==Crest.Beast||set==Crest.Rage,
                rage=wire.rage||set==Crest.Rage,fresh=true,
                life=heavy?.218f:spin?.164f:set==Crest.Reaper?.182f:set==Crest.Wanderer?.115f:.152f
            };
        }
        void ContactShape(Burst hit,float t,float away,float alpha,float flash){
            V p=hit.origin,dir=hit.direction;
            float strength=hit.charged?1.18f:1;
            float fade=alpha*(.45f+.55f*flash);
            if(hit.quick){
                // A clean cross, with the longest stroke aligned to the point.
                V point=p+dir*(away*6);
                sparks.Facet(point,dir*((16+6*away)*strength),2.45f,pearl,ice,.92f*fade);
                sparks.Facet(point,Across(dir)*((9-4*t)*strength),1.7f,pearl,champagne,.80f*fade);
                sparks.Facet(p+dir*(7+24*away),dir*4.6f,1.35f,pearl,gold,.86f*alpha);
            }else if(hit.hunt){
                // Two pieces of the leading bevel separate at the contact.
                for(int i=-1;i<=1;i+=2){
                    V ray=Unit(dir+Across(dir)*(i*.57f));
                    V center=p+ray*((7+away*(i<0?19:13))*strength);
                    sparks.Facet(center,ray*((i<0?10:7)*(1-.56f*t)),2.7f,
                        pearl,i<0?ice:champagne,.88f*alpha);
                }
            }else if(hit.moon){
                float r=(8+19*away)*strength;
                float start=dir.Bearing-86+27*t;
                // An open, silver crescent. Both horns disappear to points.
                for(int j=0;j<12;j++){
                    float u=j/12f,v=(j+1)/12f;
                    V a=V.Ray(start+144*u,1),b=V.Ray(start+144*v,1);
                    float width=4.2f*(1-t);
                    sparks.Band(p+a*r,p+b*r,p+b*(r-width*4*v*(1-v)),p+a*(r-width*4*u*(1-u)),
                        pearl,lilac,.83f*alpha,.83f*alpha,.28f);
                }
                sparks.Star(p+V.Ray(start+134,r),4.6f,28+20*t,champagne,.88f*alpha);
            }else if(hit.feral&&!hit.spin){
                // Score a crimson line next to the ivory one on a normal
                // strike. Frenzy leaves a shorter red cut on the far side.
                V side=Across(hit.stroke);
                int count=hit.rage?3:2;
                for(int j=0;j<count;j++){
                    float k=j-(count-1)*.5f;
                    float length=(j==0?19:j==1?14:10)*strength*(1-.52f*t);
                    V at=p+side*(k*(6+3*away))+hit.stroke*(away*11-j*3);
                    bool red=hit.rage?j!=1:j==1;
                    int core=red?(hit.rage?BeastInk.ember:BeastInk.scarlet):pearl;
                    sparks.Facet(at,hit.stroke*length,3.2f-j*.48f,core,
                        red?BeastInk.garnet:champagne,fade*.94f);
                }
            }
        }
        void DrawHits(float dt){
            int keep=0;
            for(int i=0;i<hitCount;i++){
                Burst hit=bursts[i];
                if(!hit.fresh)hit.age+=dt;
                hit.fresh=false;
                if(hit.age>=hit.life)continue;
                bursts[keep++]=hit;
                float t=hit.age/hit.life,away=1-(1-t)*(1-t);
                float flash=1-M.Smooth(hit.age/(hit.charged?.112f:hit.spin?.061f:.08f));
                float alpha=(1-M.Smooth((t-.12f)/.88f))*(hit.spin?.64f:1);
                if(hit.harvest>0){HarvestImpact(hit,t,away,alpha,flash);continue;}
                if(PointArt){PointHit(hit,t,away,alpha,flash);continue;}
                if(SpellBlade){SpellContact(hit,t,away,alpha,flash);continue;}
                V p=hit.origin;
                float axis=hit.direction.Bearing;
                float size=(hit.charged?22:hit.moon?16:hit.spin?9:14)*(.6f+.4f*flash);
                int tone=hit.feral?BeastInk.blood:hit.hunt?ice:hit.moon?lilac:mist;
                ContactShape(hit,t,away,alpha,flash);
                if(flash>.01f&&!hit.quick){
                    if(!hit.charged&&!hit.spin)size*=hit.moon?.76f:.68f;
                    sparks.Star(p,size*1.43f,axis+14,hit.feral?BeastInk.blood:0xffb05f,
                                (hit.feral?.48f:.24f)*flash);
                    sparks.Star(p,size,axis+14,gold,.97f*flash);
                    sparks.Star(p,size*.54f,axis+59,pearl,.84f*flash);
                }
                if(hit.charged){
                    // Broken arcs rather than a solid disc over the enemy.
                    float r=9+37*away;
                    for(int j=0;j<28;j++){
                        if(j%7>=5)continue;
                        float a=axis+(j+.7f)*360/28+15*t;
                        V e=V.Ray(a,1),f=V.Ray(a+360f/28,1);
                        float width=2.1f*(1-t);
                        sparks.Band(p+e*r,p+f*r,p+f*(r-width),p+e*(r-width),gold,tone,
                                    .62f*alpha,.58f*alpha,.18f);
                    }
                }
                int count=hit.charged?6:hit.quick?0:hit.spin?3:hit.hunt?2:hit.moon?3:hit.rage?4:3;
                for(int j=0;j<count;j++){
                    float s=M.Wrap(j*.618034f+hit.route*.17f);
                    float angle=axis+(s-.5f)*(hit.charged?360:hit.hunt?153:hit.moon?234:130);
                    bool down=hit.route==4||hit.route==5||hit.route==13||hit.spin;
                    if(down)angle=axis+(s-.5f)*130;
                    V v=V.Ray(angle,1);
                    float dist=6+away*(hit.charged?49:hit.spin?19:hit.moon?34:30)*(.69f+.58f*M.Wrap(s*4));
                    V point=p+v*dist+new V(0,(hit.moon?-8:8)*t*t);
                    if(hit.moon&&(j%2==0)){
                        sparks.Star(point,3+3*(1-t),17+38*t,j==0?gold:j==2?pearl:tone,alpha*.90f);
                    }else{
                        float length=(hit.hunt?5:hit.spin?3.9f:7.8f)*(.7f+.55f*s)*(1-.54f*t);
                        bool warm=hit.hunt?j%4==0:hit.moon?j==3:j%2==0;
                        int rim=warm?gold:tone;
                        int core=warm&&!hit.hunt?champagne:pearl;
                        if(hit.feral&&(!warm||hit.rage&&j==0)){
                            rim=BeastInk.garnet;core=hit.rage?BeastInk.ember:BeastInk.scarlet;
                        }
                        sparks.Facet(point,V.Ray(angle+(hit.hunt?47:16)*t,length),2.1f+1.2f*s,
                                     core,rim,.96f*alpha);
                    }
                }
            }
            hitCount=keep;
        }
    }
}
