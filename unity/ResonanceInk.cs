using System;
using UnityEngine;

namespace Sakiko.Live {
    internal sealed partial class StrikeArt {
        // A separate budget keeps a swarm of orbs from clipping the finale
        // ribbon. Ids are per launch, not the instance ids of pooled objects.
        struct Shard {
            internal int id,seen;
            internal V prior,tail;
        }
        readonly Shard[] shards=new Shard[16];
        StrikeInk shardInk;
        internal int ShardFrame=-1;
        void ClearShards(){
            ShardFrame=-1;
            Array.Clear(shards,0,shards.Length);
            if(shardInk!=null)shardInk.Hide();
        }
        int ShardSlot(int id){
            int oldest=0;
            for(int i=0;i<shards.Length;i++){
                if(shards[i].id==id)return i;
                if(shards[i].seen<shards[oldest].seen)oldest=i;
            }
            return oldest;
        }
        void DrawShards(float[] x,MeshRenderer layer,Color32 tint,Texture2D page,int main){
            if(shardInk==null)shardInk=new StrikeInk(2304,-1,"Sakiko | Reaper glass");
            int count=Math.Min(shards.Length,(int)x[36]);
            shardInk.Begin(layer,tint);
            for(int i=0;i<count;i++){
                int k=39+i*6,id=(int)x[k],slot=ShardSlot(id);
                V p=new V(x[k+1]*64,-x[k+2]*64);
                bool bound=x[k+4]>0,returning=x[k+5]>0;
                float age=x[k+3],phase=age*1.47f+id*.381966f;
                float roll=M.Wave(phase);
                int rim=bound?gilt:iris,core=bound?champagne:lilac;
                Shard a=shards[slot];
                if(a.id!=id||a.seen!=Time.frameCount-1||(p-a.prior).Mag>149)
                    a=new Shard{id=id,prior=p,tail=p};
                // Time-filter the room-space path. FixedUpdate can provide
                // identical positions twice, so never infer speed per frame.
                a.tail=V.Mix(a.tail,p,M.Response(Time.deltaTime,returning?16:24));
                V path=p-a.tail;
                float length=Math.Min(path.Mag,returning?96:30);
                V d=Unit(path),normal=Across(d);
                float near=M.Smooth((180-(p-center).Mag)/150);
                if(length>2){
                    V prev=p,pad=normal*(returning?3.3f:1.6f);
                    float alpha=(returning?.69f:.34f)+near*.2f;
                    for(int j=1;j<=7;j++){
                        float t=j/7f;
                        V next=p-d*(length*t)+normal*((id%2==0?1:-1)*.35f*length*t*(1-t));
                        V thin=normal*((1-t)*(returning?3.3f:1.6f));
                        shardInk.Band(prev+pad,next+thin,next-thin,prev-pad,core,rim,alpha*(1-t+1/7f),alpha*(1-t),.22f);
                        shardInk.Thread(prev,next,.92f,pearl,alpha*(1-t));
                        pad=thin;prev=next;
                    }
                }
                V axis=V.Ray(phase*127+id*73,1);
                if(returning&&length>6)axis=V.Ray(d.Bearing+roll*13,1);
                float w=2.3f+1.85f*(.5f+.5f*roll),size=8+1.6f*near;
                shardInk.Facet(p,axis*(size+2),w+2,core,rim,.31f);
                shardInk.Facet(p,axis*size,w,pearl,rim,.98f);
                V edge=Across(axis)*w;
                shardInk.Thread(p-axis*size,p-axis*(.24f*size)+edge,1,gold,.93f);
                shardInk.Thread(p-axis*(.24f*size)+edge,p+axis*size,.92f,champagne,.86f);
                shardInk.Star(p+axis*(size*.56f),4+near*3,33,core,.48f+.4f*roll);
                // A single small notation mark on occasional free-flying keys.
                if(id%5==0&&!returning&&count<5){
                    V q=p-axis*5+Across(axis)*6;
                    shardInk.Facet(q,new V(2.6f,-1),2,champagne,core,.76f);
                    shardInk.Thread(q+new V(2,-1),q+new V(2,-8),1.3f,core,.76f);
                }
                a.prior=p;a.seen=Time.frameCount;shards[slot]=a;
            }
            shardInk.End(layer,page,main);
            if(shardInk.HasInk)ShardFrame=Time.frameCount;
        }
        void TakeShard(HarvestCue f,V h,V p){
            if(f.pickup<0||(p-h).Mag<22)return;
            float t=M.Sat(f.pickup/.18f),k=maskScale;
            float attenuation=f.Attack?.34f:f.readyTime<.25f?.52f:1;
            int tone=f.golden?honey:lilac;
            // Only the pickup event opens the inner stroke. Keep the
            // travelling crystal on the physical object right up to pickup.
            V from=f.pickupPoint;
            if((from-h).Mag>162*k)return;
            V normal=Across(Unit(h-from));
            float end=M.Smooth(t*2.5f),start=M.Smooth((t-.17f)*2.2f);
            V prev=V.Mix(from,h,start)+normal*(45*k*start*(1-start));
            for(int i=1;i<=6&&start<end;i++){
                float u=M.Mix(start,end,i/6f);
                V next=V.Mix(from,h,u)+normal*(45*k*u*(1-u));
                Filament(prev,next,1.55f*k,tone,attenuation*.85f);
                prev=next;
            }
            float flash=attenuation*(1-M.Smooth((t-.32f)/.68f));
            Glint(h+Unit(p-h)*(5*k),k*(8+9*flash),36+20*t,tone,flash);
        }
        V parrySpot,impactHub;
        float lastParry=10,lastWound=10;
        void BraceLight(HarvestCue f,V h,V tip){
            float k=maskScale;
            if(f.parry>=0&&f.parry<.15f&&f.guard>.07f){
                if(f.parry<lastParry)parrySpot=V.Mix(h,tip,.77f);
                float t=f.parry/.15f,fade=1-M.Smooth(t);
                Glint(parrySpot,21*k,42,ice,fade);
                for(int i=0;i<5;i++){
                    V ray=V.Ray(i*137+21,1);
                    V point=parrySpot+ray*(k*(5+36*t));
                    Filament(point,point+ray*(k*13*fade),k*1.75f,pearl,fade);
                }
            }
            lastParry=f.parry;
            if(f.guard>=0&&f.guard<.26f){
                if(f.guard<lastWound)impactHub=maskHead+new V(0,55*k);
                float age=f.guard/.26f,pulse=1-M.Smooth(f.guard/.097f);
                float fade=(1-M.Smooth(age))*f.weight*(f.Attack?.75f:1);
                float span=46+12*f.weight;
                V dir=f.side;
                V centerHit=impactHub+dir*(55*k);
                // Open, asymmetric broken facets on the incoming side only.
                // Gold outer rim and a dark red split instead of a full shield.
                for(int i=0;i<8;i++){
                    float a=i*.25f-1,b=a+.25f;
                    V r=V.Ray(dir.Bearing+a*span,1),s=V.Ray(dir.Bearing+b*span,1);
                    float shift=age*age*(22+6*(i%3));
                    float width=k*(6+12*pulse)*(1-.57f*Math.Abs(a));
                    V outer=impactHub+r*((58+shift)*k),next=impactHub+s*((58+shift)*k);
                    V mid=V.Mix(outer,next,.39f)-r*width;
                    trail.Band(outer,next,mid,mid,champagne,carmine,.58f*fade,.81f*fade,.12f);
                    Filament(outer,V.Mix(outer,next,.86f),2.35f*k,gold,fade);
                    Filament(outer,mid,k*1.3f,i%3==0?roseFire:pearl,fade*pulse);
                    V away=V.Ray(dir.Bearing+137.5f*i,1);
                    V p=centerHit+away*((8+(1-(1-age)*(1-age))*(32+8*(i%4)))*k);
                    V axis=V.Ray(away.Bearing+age*79,k*(5+5*(i%2))*(1-.57f*age));
                    StrikeInk part=InFront(p-axis,p+axis,5*k)>.65f?sparks:trail;
                    part.Facet(p,axis,k*2.65f,i%3==1?roseFire:hotSteel,i%3==1?garnet:gold,fade);
                }
                Glint(centerHit,(12+19*pulse)*k,dir.Bearing+34,champagne,fade);
            }
            lastWound=f.guard;
            if(f.live&&!f.armored&&f.finish>=f.endurance&&f.finish<f.endurance+.112f){
                float t=M.Smooth((f.finish-f.endurance)/.112f);
                V cross=Across(Unit(tip-h));
                for(int i=0;i<6;i++){
                    V anchor=V.Mix(h,tip,.14f+.116f*i);
                    V offset=cross*((i%2==0?1:-1)*(1-t)*(21+5*(i%3))*k);
                    Filament(anchor+offset,anchor+offset*.55f,k*1.95f,roseFire,(1-t)*.77f);
                }
            }
        }
    }
}
