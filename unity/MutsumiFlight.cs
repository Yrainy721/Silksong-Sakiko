using UnityEngine;
using FlightState=ClockworkHatchling.State;

public sealed partial class SakikoMotion {
    // Draw in the draft's right-facing, Y-down coordinates. The parent uses
    // TK2D's *left*-facing convention and already performs the gameplay flip.
    // 20 short bones per ear; four independent strips + six cutouts in one mesh.
    sealed class MutsumiFlight {
        const float Unit=.00582f,Rad=Mathf.Deg2Rad,Tau=2f*Mathf.PI;
        const int N=20, Limit=208;
        readonly Vector3[] xyz=new Vector3[Limit],normals=new Vector3[Limit];
        readonly Color32[] colors=new Color32[Limit];
        readonly Vector2[] tex=new Vector2[Limit];
        readonly int[] indices=new int[600];
        struct Joint {public float x,y,s,c,r,a;}
        readonly Joint[] curve=new Joint[N+1];
        int count,ntri;
        float cs,sn,kx,ky,low;
        Color32 tint;
        float flap,breath,blinkAt,blinkClock,reply,more,blinkSeed;
        float attack,wind,drop,sleep,listen,wince,direction,swing,turn;
        float since,born,impulse;
        FlightState last;
        bool first=true;
        public MutsumiFlight(int id){
            // Do not take random numbers from the game's global generator.
            uint bits=unchecked((uint)id*2654435761u);
            float a=(bits>>9)*(1f/8388608f);
            breath=Tau*a;flap=Tau*((bits&65535)/65536f);more=.966f+.068f*a;
            blinkAt=1.24f+a*2.73f;blinkSeed=a;
            for(int i=0;i<Limit;i++)normals[i]=Vector3.back;
        }
        static float Approach(float a,float b,float speed,float dt){
            return a+(b-a)*(1f-Mathf.Exp(-dt*speed));
        }
        static float Smooth(float t){
            t=Mathf.Clamp01(t);return t*t*(3-2*t);
        }
        static float Cycle(float a){return a>=Tau?a-Tau:a;}
        // The simulation supplies the position, face and state transitions.
        // Only the drawing, not the Rigidbody, is offset for a wing beat.
        public void Paint(Mesh mesh,FlightState state,string clip,Vector2 velocity,
                          Vector3 scale,Color32 color,float ground,float toward,float facing,float dt,float nod=0){
            dt=Mathf.Clamp(dt,0,.065f);
            bool striking=state==FlightState.Attack;
            bool waiting=state==FlightState.Aggro;
            bool hit=state==FlightState.Recoil;
            bool blinkIn=clip=="Hatch",tele=state==FlightState.Tele||clip=="Tele Start";
            bool singing=state==FlightState.Sing;
            bool rise=clip=="Rest End";
            bool seated=state==FlightState.BenchResting&&!rise;
            bool lowering=state==FlightState.BenchRestLower;
            bool change=first||last!=state;
            if(change){
                since=0;
                if(hit)impulse=1;
                if(singing)reply=0;
                last=state;
            }
            if(first){
                born=blinkIn?0:1;
                attack=striking?1:0;sleep=seated?1:0;listen=singing?1:0;
                wind=waiting?1:0;drop=lowering?1:0;
                direction=facing;
            }
            if(blinkIn)born=Mathf.Min(1,born+dt*3.2f);
            else born=1;
            since+=dt;
            swing=Approach(swing,Mathf.Clamp(velocity.y*.85f,-11f,11f),10,dt);
            if(direction!=facing){direction=facing;turn=1;}
            turn=Mathf.Max(0,turn-dt*6.8f);
            float flick=Mathf.Sin(Mathf.PI*turn);
            attack=Approach(attack,striking?1:tele?.78f:0,striking?29:hit?36:18,dt);
            wind=Approach(wind,waiting?1:0,16,dt);
            drop=Approach(drop,lowering?1:0,13,dt);
            sleep=Mathf.MoveTowards(sleep,seated?1:0,(seated?2.65f:4.7f)*dt);
            float nap=Smooth(sleep);
            listen=Approach(listen,singing?1:0,singing?12:17,dt);
            impulse=Mathf.Max(0,impulse-3.05f*dt);
            wince=Approach(wince,hit&&since<.092f?1:0,hit?31:22,dt);
            float bounce=Mathf.Sin(impulse*Mathf.PI);
            float hurry=Mathf.Clamp01((Mathf.Abs(velocity.x)-2f)*.13f);
            float speed=(2.5f+.28f*wind+.38f*hurry+.44f*attack-.4f*listen)*(1-.77f*nap);
            flap=Cycle(flap+Tau*speed*more*dt);breath=Cycle(breath+Tau*dt*more/3.2f);
            reply=Cycle(reply+Tau*dt*more/1.065f);
            float beat=.5f-.5f*Mathf.Cos(reply);
            float chirp=Mathf.Max(listen*beat*beat,nod*.57f);
            blinkClock+=dt;
            if(blinkClock>blinkAt+.12f){
                blinkClock=0;blinkSeed=Mathf.Repeat(blinkSeed+.618034f,1f);blinkAt=2.07f+blinkSeed*2.73f;
            }
            float blink=Smooth(1-Mathf.Abs(blinkClock-blinkAt)/.101f);
            float lids=Mathf.Max(blink,Mathf.Max(wince,Mathf.Max(1-born,Mathf.Max(Smooth(nap*1.46f),chirp))));
            int face=Mathf.Clamp(Mathf.RoundToInt(4*lids),0,4);
            if(chirp>.085f)face+=5;
            else if(face==0&&attack>.39f)face=10;
            float air=(1-nap)*(1-attack);
            float wiggle=2.5f*Mathf.Cos(breath);
            float pitch=wiggle*air+14*attack-6*chirp+10*nap-13*bounce-4.5f*wind+
                        3.7f*flick+(1-nap)*(3.2f*hurry-swing*(.44f+.42f*attack));
            float hover=(5*Mathf.Sin(flap-1.75f)+7*Mathf.Sin(2*breath-.8f))*air
                        -5*attack+4*chirp-6*bounce+3*wind;
            float pop=.59f+.41f*Smooth(born)+.095f*Mathf.Sin(born*Mathf.PI);
            float stretch=.034f*attack-.058f*bounce+.012f*nap*Mathf.Sin(breath);
            cs=Mathf.Cos(pitch*Rad);sn=Mathf.Sin(pitch*Rad);
            kx=Unit*scale.x*toward*pop*(1+stretch-.105f*flick);
            ky=Unit*scale.y*pop*(1-stretch-.022f*nap);
            count=ntri=0;tint=color;
            // Measured points of the actual fringe and chin, not the transparent
            // corners of the atlas cell. Include the ear tips while folding.
            low=Mathf.Min(Y(-70,53),Y(68,58));
            low=Mathf.Min(low,Mathf.Min(Y(-18,57),Y(21,58)));
            float fold=Mathf.Max(nap,.32f*drop+.68f*(1-Smooth(born)));
            float spread=Mathf.Clamp01(attack+.22f*wind);
            Ear(1,spread,fold,chirp,bounce,flick);
            Card(face,0,-20,0,100,1);
            Ear(-1,spread,fold,chirp,bounce,flick);
            Card(11,0,-20,0,100,1);
            Card(13,-59,-10,17+5*Mathf.Sin(flap),24*.86f,1);
            Card(12,62,-12,-12,24*.62f,1);
            float off=-hover*ky;
            if(sleep>0||seated||rise){
                // GroundPoint comes from the same raycast as the vanilla rest.
                float contact=ground-low+.006f;
                float weight=seated?Smooth(sleep*2.24f):Smooth(sleep);
                off=Mathf.Max(contact,Mathf.Lerp(off,contact,weight));
            }
            for(int i=0;i<count;i++)xyz[i].y+=off;
            mesh.Clear(true);
            mesh.SetVertices(xyz,0,count);mesh.SetUVs(0,tex,0,count);
            mesh.SetNormals(normals,0,count);mesh.SetColors(colors,0,count);
            mesh.SetTriangles(indices,0,ntri,0,false);
            mesh.bounds=new Bounds(Vector3.zero,new Vector3(3.4f,3.4f,.4f));
            first=false;
        }
        float Y(float x,float y){return -(sn*x+cs*(y+21))*ky;}
        void Point(float x,float y,int tile,float u,float v){
            xyz[count]=new Vector3((cs*x-sn*(y+21))*kx,Y(x,y),0);
            tex[count]=new Vector2(((tile&3)+u)*.25f,1-((tile>>2)+v)*.25f);
            colors[count++]=tint;
        }
        void Pair(int a,int b,int c,int d,bool invert){
            indices[ntri++]=a;indices[ntri++]=invert?c:b;indices[ntri++]=invert?b:c;
            indices[ntri++]=a;indices[ntri++]=invert?d:c;indices[ntri++]=invert?c:d;
        }
        void Card(int tile,float x,float y,float angle,float half,int side){
            int at=count;
            float c=half*Mathf.Cos(angle*Rad),s=half*Mathf.Sin(angle*Rad);
            // Transparent guard bands on all cards. Keep the sampler inside
            // the tile when it selects a smaller mip level.
            const float m=.018f,r=1-2*m;
            c*=r;s*=r;
            Point(x+side*(-c+s),y-s-c,tile,m,m);
            Point(x+side*( c+s),y+s-c,tile,1-m,m);
            Point(x+side*( c-s),y+s+c,tile,1-m,1-m);
            Point(x+side*(-c-s),y-s+c,tile,m,1-m);
            Pair(at,at+1,at+2,at+3,kx*ky*side<0);
        }
        void Ear(int side,float dive,float fold,float chirp,float bounce,float flick){
            float len=(side<0?105:94)*(1-.27f*fold-.06f*dive)/N;
            float x=side<0?-59:58,y=-16;
            for(int i=0;i<=N;i++){
                float t=i/(float)N;
                float phase=flap-.94f*t+.1f*side;
                float fly=-13+41*Mathf.Sin(phase)+15*t*t;
                float sweep=-48+23*t+9*Mathf.Sin(phase);
                float angle=Mathf.Lerp(Mathf.Lerp(fly,sweep,dive),23+90*t+2*Mathf.Cos(breath),fold);
                angle+=chirp*6*Mathf.Sin(flap*1.5f)+t*(bounce*17+side*flick*8-wind*5);
                float c=Mathf.Cos(angle*Rad),s=Mathf.Sin(angle*Rad);
                if(i>0){x+=side*c*len;y+=s*len;}
                float width=i==N?.6f:(10+13*Mathf.Sin(Mathf.PI*t*.84f))*Mathf.Min(1,Mathf.Sqrt(8.5f*(1-t)));
                curve[i]=new Joint{x=x,y=y,s=s,c=c,r=width*(1-.22f*dive),a=angle};
            }
            Ribbon(side,true);Ribbon(side,false);
            Joint tip=curve[14];
            Card(12,tip.x-side*tip.s*tip.r*.31f,tip.y+tip.c*tip.r*.31f,tip.a+.5f,24*.72f,side);
        }
        void Ribbon(int side,bool edge){
            bool invert=kx*ky*side<0;
            int tile=edge?15:14;
            for(int i=0;i<=N;i++){
                Joint j=curve[i];
                float r=j.r+(edge?1.72f:0);
                float u=(16+224*i/(float)N)/256;
                float x=j.x,y=j.y;
                if(edge&&i==N){x+=side*j.c*1.6f;y+=j.s*1.6f;}
                int at=count;
                Point(x+side*j.s*r,y-j.c*r,tile,u,.0625f);
                Point(x-side*j.s*r,y+j.c*r,tile,u,.9375f);
                if(i>0)Pair(at-2,at,at+1,at-1,invert);
                if(edge)low=Mathf.Min(low,Mathf.Min(xyz[at].y,xyz[at+1].y));
            }
        }
    }
}
