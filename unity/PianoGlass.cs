using System;

namespace Sakiko.Live {
    internal sealed partial class OvertureArts {
        const int Ebony=0x241e42,Indigo=0x594e93,Ivory=0xfff7eb,Brass=0xd9a46b;
        // A broken keyboard suspended around a clear centre. Layout uses
        // the saved cue, never from Unity's gameplay random stream.
        static float Scatter(float seed,float index){
            return M.Wrap(M.Wave(seed+index*.1731f)*1543.87f);
        }
        void Piano(Cue c,bool down){
            for(int row=0;row<2;row++){
                bool black=row==1;
                for(int i=0;i<7;i++){
                    if(black&&(i==2||i==6))continue;
                    float u=i+(black?.5f:0);
                    // Twelve independent keys, six on each flank. Shuffle
                    // the slots once per cast, including the short recast.
                    int id=black?7+i-(i>2?1:0):i;
                    int slot=(id*5+(int)(12*Scatter(c.seed,41)))%12;
                    float side=slot<6?-1:1;
                    int lane=slot%6;
                    float seed=Scatter(c.seed,id+20);
                    float a=Scatter(c.seed,id),b=Scatter(c.seed,id+53);
                    float g=Scatter(c.seed,id+77);
                    float rise=M.Smooth((c.t-.22f*b-.095f*seed)/.55f);
                    if(rise<.006f)continue;
                    float depth=.51f+.43f*g;
                    float x=side*(125+81*(lane%2)+44*(a-.5f));
                    float y=-133+lane*49+42*(b-.5f)+side*14;
                    float gap=1-rise;
                    float press=0,flight=0,alpha=rise*(1-.041f*u);
                    // A chord goes down at once. Let the tips travel further
                    // than the pivots before they break away from the board.
                    bool chord=!black&&(i==0||i==2||i==4||i==6);
                    if(down){
                        float s=Math.Max(0,c.age-.025f*seed);
                        press=1-M.Sat(1-s/.069f)*M.Sat(1-s/.069f);
                        flight=M.Smooth((s-.038f)/.202f);
                        alpha*=1-M.Smooth((s-.082f)/.195f);
                    }
                    if(alpha<.005f)continue;
                    float hit=(chord?1:.27f)*press;
                    float turn=-64+128*Scatter(c.seed,id+95)+gap*78*(seed-.5f)+flight*(seed-.5f)*275;
                    V dir=V.Ray(turn,1);
                    V rowAxis=c.Offset(dir.x,dir.y),vertical=c.Offset(-dir.y,dir.x);
                    float k=c.k*depth;
                    V width=rowAxis*(depth*(black?5.5f:10.4f));
                    V ivory=vertical*(50*depth);
                    // Keep even the inward press outside the face. Flight
                    // and the two broken halves move away from the cast.
                    V mid=c.Point(x+side*(gap*23-press*7+flight*(51+69*a)),
                                  y+gap*(19+34*seed)+hit*11+flight*(118*Scatter(c.seed,id+31)-59));
                    V toe=mid+ivory*.5f,back=mid-ivory*.5f;
                    if(black){
                        back+=vertical*(-5*depth);
                        toe=back+ivory*.61f;
                    }
                    float lit=M.Smooth((c.t-.51f-u*.022f)/.23f);
                    if(chord&&down){
                        V up=c.Offset(0,-24*hit);
                        glass.Band(toe-width,toe+width,toe+width+up,toe-width+up,
                                   Warm,Glass,alpha*.91f,alpha*.91f,.018f);
                        glass.Facet(toe+c.Offset(0,10),c.Offset(.8f,14+8*press),3*k,
                                    Ice,Gold,alpha*press);
                    }
                    // Keep the whole key, bevels, fragments and sparks on
                    // the rear plane even if the hero crosses an old cast.
                    StrikeInk ink=glass;
                    float power=alpha*.91f;
                    if(!black&&flight>.001f){
                        V split=V.Mix(back,toe,.35f+.28f*seed);
                        V gapAxis=(rowAxis*(seed-.5f)+vertical*.62f)*(flight*29);
                        V rim=split-gapAxis,tip=split+gapAxis;
                        Key(ink,back-gapAxis,rim,width,k,false,false,lit,0,power,c.zap);
                        Key(ink,tip,toe+gapAxis,width,k,false,chord,lit,press,power,c.zap);
                        ink.Thread(rim-width,rim+width,2.6f*k,Gold,power);
                        ink.Facet(tip,vertical*(3*depth),width.Mag,Ice,Gold,power);
                    }else Key(ink,back,toe,width,k,black,chord,lit,down?press:0,power,c.zap);
                }
            }
        }
        static void Key(StrikeInk ink,V back,V toe,V width,float k,bool black,bool chord,
                        float lit,float hit,float a,bool zap){
            V far=width*.89f;
            V low=new V(0,(black?5:4)*k);
            V b=back-far,d=back+far,l=toe-width,r=toe+width;
            // Ink outlines keep the silhouette readable in a pale room.
            ink.Band(b-far*.11f,d+far*.11f,r+width*.11f+low,l-width*.11f+low,
                     Ebony,Indigo,a,a,1);
            ink.Band(l,r,r+low,l+low,black?Indigo:Blue,Ebony,a,a,.99f);
            ink.Band(l,r,d,b,black?Ebony:Ivory,black?Indigo:Blue,a,a,.96f);
            ink.Thread(b,l,1.55f*k,black?Glass:Lilac,a*.91f);
            ink.Thread(d,r,1.32f*k,black?Ebony:Ice,a);
            ink.Thread(l,r,(black?1.1f:1.72f)*k,black?Glass:Ice,a);
            if(black){
                ink.Thread(b,d,k*1.8f,Gold,a*.72f);
            }else if(chord){
                float burst=a*lit*(.55f+.45f*hit);
                ink.Band(l,r,V.Mix(r,d,.47f),V.Mix(l,b,.47f),
                         zap?Gold:Warm,Lilac,burst,burst,.018f);
                ink.Thread(l+low,r+low,2.3f*k,Gold,burst);
                if(hit>.04f)ink.Star(toe+low,k*(6+7*hit),13,Warm,burst);
            }
        }
        void FloatGlass(Cue c,bool down){
            // Most of the mirror sits opposite the keys. Pieces rise along
            // skewed paths and come to a dead stop before the downbeat.
            for(int i=0;i<13;i++){
                float f=M.Wrap(.14f+.618034f*i+c.seed*.44f);
                float g=M.Wrap(.67f+.414214f*i);
                bool large=i%4==0;
                float p=M.Smooth((c.t-.035f*(i%7))/.748f);
                float x=i==12?255:i==10?112:-(101+f*141);
                float y=i==12?-112:i==10?-137:14-g*180;
                V rest=c.Point(x,y);
                V at=rest+c.Offset(32*(g-.47f)*(1-p),(35+54*f)*(1-p));
                float spin=f*.61f+.02f+(1-p)*(.46f+.3f*g);
                float angle=-68+g*93-(1-p)*109;
                float a=p*(large?.88f:.69f),size=1;
                if(down){
                    // Snap inward along the previous trajectory. Leave the
                    // thin streaks behind the silhouette as the glass folds.
                    float time=M.Sat(c.age/(.14f+.087f*g));
                    float fly=time*time;
                    V end=i%2==0?c.grip:c.open;
                    at=V.Mix(rest,end,fly);
                    spin+=.62f*fly;angle+=111*fly;
                    size=1-.88f*fly;
                    a*=1-M.Smooth((time-.69f)/.31f);
                    if(time<1){
                        V tail=V.Mix(rest,end,Math.Max(0,fly-.39f));
                        V w=Across(Axis(at-tail))*(c.k*(large?5:2));
                        Strip(glass,tail,at,w*.04f,w,Ice,Glass,0,a*fly,.48f);
                    }
                }
                if(a<.013f)continue;
                V axis=V.Ray(angle,c.k*size*(large?22+g*12:6+g*9));
                axis.x*=c.side;
                float bevel=c.k*size*(large?9+f*6:2+4*f);
                Mirror(at,axis,bevel,spin,a,i%3==0?Gold:Ice,i%4==1||i==4);
            }
            if(down){
                for(int i=0;i<9;i++){
                    float seed=M.Wrap(.19f+i*.618034f+c.seed);
                    float t=M.Sat(c.age/Decay),fade=M.Smooth(t*6)*(1-M.Smooth(t));
                    V pos=c.Point(80+seed*157+(i%2==0?1:-1)*46*t,
                                  11-54*seed+82*t*t-19*M.Wave(.5f*t));
                    V axis=V.Ray(9+seed*51+t*(i%2==0?197:-136),(5+8*seed)*c.k*(1-t*.65f));
                    axis.x*=c.side;
                    Mirror(pos,axis,3.6f*c.k,t*1.15f+seed,fade*.86f,Gold,i%3==0);
                }
            }
        }
        // An irregular sliver with two differently lit planes and one sharp
        // highlight. The width changes sign as the reflecting surface turns.
        void Mirror(V p,V axis,float breadth,float turn,float alpha,int rim,bool near){
            float across=M.Cos(turn);
            float w=breadth*(across<0?-1:1)*(.12f+.88f*Math.Abs(across));
            V n=Across(Axis(axis))*w;
            V basePt=p-axis,tip=p+axis,corner=p+axis*.37f+n,heel=p-axis*.28f-n*.69f;
            float spec=1-M.Smooth(Math.Abs(M.Wave(turn+.087f))*3.1f);
            StrikeInk pass=near&&FrontWeight(basePt,tip,breadth+1)>.99f?edge:glass;
            int bright=across<0?Glass:Pearl;
            pass.Band(basePt,tip,corner,corner,bright,Indigo,alpha,alpha*.91f,.65f);
            pass.Band(tip,basePt,heel,heel,across<0?Ice:Blue,Wine,alpha*.91f,alpha*.68f,.76f);
            pass.Thread(corner,tip,1.92f*unit,rim,alpha);
            pass.Thread(basePt,corner,1.3f*unit,Ice,alpha*(.48f+.49f*spec));
            if(spec>.045f)pass.Band(tip,corner,heel,heel,rim,Ice,alpha*spec,alpha*spec,.07f);
        }
    }
}
