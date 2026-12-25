using System;

namespace Sakiko.Live {
    internal sealed partial class OvertureArts {
        const int Ebony=0x241e42,Indigo=0x594e93,Ivory=0xfff7eb,Brass=0xd9a46b;
        // Seven naturals, with the two and three accidentals set back and
        // raised above the whites. Both rows share the same vanishing line.
        void Piano(Cue c,bool down){
            for(int row=0;row<2;row++){
                bool black=row==1;
                for(int i=0;i<7;i++){
                    if(black&&(i==2||i==6))continue;
                    float u=i+(black?.5f:0);
                    float seed=M.Wrap(c.seed+i*.618034f);
                    float rise=M.Smooth((c.t-.048f*u)/.59f);
                    if(rise<.006f)continue;
                    float depth=1-.052f*u;
                    float x=83+u*(25-.65f*u)+(i>2?10:0);
                    float y=14-(x-83)*.358f-(i>2?5:0);
                    float gap=1-rise;
                    float press=0,flight=0,alpha=rise*(1-.041f*u);
                    // A chord goes down at once. Let the tips travel further
                    // than the pivots before they break away from the board.
                    bool chord=!black&&(i==0||i==2||i==4||i==6);
                    if(down){
                        float s=Math.Max(0,c.age-.003f*i);
                        press=1-M.Sat(1-s/.069f)*M.Sat(1-s/.069f);
                        flight=M.Smooth((s-.063f)/.225f);
                        alpha*=1-M.Smooth((s-.052f)/.213f);
                    }
                    if(alpha<.005f)continue;
                    float hit=(chord?1:.27f)*press;
                    float slant=.235f+gap*(seed-.5f)*1.28f+flight*(.84f-seed*2);
                    float turn=-.358f+(1-rise)*(seed-.5f)+flight*(seed-.4f);
                    float k=c.k*depth;
                    V width=c.Offset(1,turn)*(depth*(black?5.9f:11.55f));
                    V ivory=c.Offset(slant,1)*(54*depth);
                    V toe=c.Point(x+gap*(15+seed*19)+flight*(seed-.4f)*72,
                                  y+gap*(23+38*seed)+hit*22+flight*(39+41*seed));
                    V back=toe-ivory-c.Offset(0,hit*14);
                    if(black){
                        back+=c.Offset(0,-5*depth);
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
                    // Switch whole keys, including bevels. The inner row
                    // passes behind a wrist before it can cover the glove.
                    bool near=i<3&&FrontWeight(back,toe,width.Mag+5*k)>.99f;
                    StrikeInk ink=near?edge:glass;
                    float power=alpha*(near?.95f:.86f);
                    Key(ink,back,toe,width,k,black,chord,lit,down?press:0,power,c.zap);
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
