using System;

namespace Sakiko.Live {
    internal sealed partial class StrikeArt {
        const int wine=0x742054,rose=0xfa6587,mauve=0xab65cf,peach=0xffdfc3;
        // Retain the last few world-space points from the first sprint
        // slash while the second starts its own, independent stroke.
        readonly Mark[] echo=new Mark[40];
        int echoCount;
        const float echoLife=.105f;
        void RememberDash(){
            if(runCount<2)return;
            echoCount=runCount;
            Array.Copy(run,echo,echoCount);
        }
        void AgeEchoes(float dt){
            for(int i=0;i<echoCount;i++){
                echo[i].age+=dt;
                if(echo[i].age>=echoLife){echoCount=i;break;}
            }
            if(echoCount>1)SpellTrail(echo,echoCount,echoLife,7);
        }
        void EdgeGlint(V h,V p,float power){
            V edge=p-h;
            if(edge.Mag<24)return;
            bool witch=set==Crest.Witch;
            V axis=Unit(edge);
            float clear=InFront(p-axis*23,p+axis*4,4);
            trail.Facet(p-axis*9,axis*15,witch?4:2.7f,witch?rose:arctic,witch?wine:deepBlue,.83f*power);
            sparks.Facet(p-axis*7,axis*11,1.84f,pearl,witch?champagne:ice,.98f*power*clear);
            if(witch&&(path==7||path==8)){
                V side=Across(axis)*(path==8?-1:1);
                V root=p-axis*Math.Min(edge.Mag*.43f,61);
                trail.Band(root+side*8,p,p-axis*17,root-side*3,peach,rose,.07f*power,.94f*power,.44f);
                trail.Band(p-axis*22,p-axis*38+side*12,p-axis*30,root,rose,wine,.89f*power,.68f*power,.26f);
            }
        }
        // Limit both tangents to the current interval. Fast turns keep
        // their curvature without overshooting the two sampled tips.
        static V Bevel(V a,V b,V left,V right,float t){
            float u=1-t;
            return V.Mix(a,b,t*t*(3-2*t))+(left*u-right*t)*(u*t);
        }
        void SpellTrail(Mark[] marks,int count,float span,int route){
            bool witch=set==Crest.Witch;
            bool large=route==9||route==16;
            bool reverse=route==2||route==8||route==6;
            float weight=witch?(large?1.23f:route==7?.86f:1):.59f;
            float spacing=large?56:45;
            for(int i=1;i<count;i++){
                Mark a=marks[i],b=marks[i-1];
                V jump=b.tip-a.tip;
                float len=jump.Mag;
                if(len<.5f||len>295)continue;
                V left=i+1==count?jump:Unit(b.tip-marks[i+1].tip)*len;
                V right=i==1?jump:Unit(marks[i-2].tip-a.tip)*len;
                int pieces=Math.Min(6,1+(int)(len/32));
                V p=a.tip,inward=Unit(a.guard-a.tip);
                float age=a.age/span;
                float strength=a.power*(1-M.Smooth(age));
                float distance=a.travel;
                for(int j=1;j<=pieces;j++){
                    float f=(float)j/pieces;
                    V q=Bevel(a.tip,b.tip,left,right,f);
                    V inward2=Unit(V.Mix(a.guard,b.guard,f)-q);
                    float age2=M.Mix(a.age,b.age,f)/span;
                    float value=M.Mix(a.power,b.power,f)*(1-M.Smooth(age2));
                    float width=(13+8*strength)*weight,wide=(13+8*value)*weight;
                    V seam=p+inward*(3.8f*weight),end=q+inward2*(3.8f*weight);
                    float clear=InFront(p,q,4*weight);
                    trail.Band(p,q,q+inward2*wide,p+inward*width,witch?rose:ice,witch?wine:deepBlue,
                               strength*.68f,value*.68f,.03f);
                    trail.Band(p,q,end,seam,witch?peach:pearl,witch?rose:arctic,
                               strength*.9f,value*.9f,.52f);
                    if(clear>.01f)sparks.Band(p,q,end,seam,witch?champagne:pearl,witch?rose:ice,
                               strength*clear*.89f,value*clear*.89f,.12f);
                    float next=M.Mix(a.travel,b.travel,f);
                    if(witch){
                        // Distance along this cut, not the render frame, fixes
                        // each thorn to the original point on the ribbon.
                        int tooth=(int)((distance+12)/spacing)+1;
                        float anchor=spacing*tooth-12;
                        if(next>=anchor&&next>distance){
                            float at=(anchor-distance)/(next-distance);
                            float ageHere=M.Mix(age,age2,at);
                            V root=V.Mix(p,q,at);
                            V spine=Unit(V.Mix(inward,inward2,at)),tangent=Unit(q-p);
                            float tilt=(tooth%3==0?-.47f:1);
                            float gain=weight*(.77f+.23f*M.Cos(tooth*.27f));
                            float thrust=9+16*M.Smooth(ageHere/.46f);
                            V thorn=root+spine*(tilt*gain*thrust)-tangent*(gain*(reverse?14:10));
                            V hook=root+spine*(tilt*gain*6)-tangent*7;
                            float alpha=M.Mix(strength,value,at);
                            trail.Band(root+tangent*4,root-tangent*5,thorn,hook,rose,wine,alpha,.83f*alpha,.82f);
                            trail.Thread(root,thorn,1.55f*gain,champagne,.8f*alpha);
                            sparks.Thread(root,thorn,1.05f*gain,peach,.74f*alpha*InFront(root,thorn,2));
                            if(large||tooth%2==0)
                                trail.Facet(thorn-tangent*(12*ageHere),tangent*4,2.25f,rose,mauve,.87f*alpha);
                        }
                    }
                    p=q;inward=inward2;age=age2;strength=value;distance=next;
                }
            }
        }
        void SpellContact(Burst hit,float t,float away,float alpha,float flash){
            V p=hit.origin,dir=hit.direction;
            if(dir.Mag<.4f)dir=new V(1,0);
            bool witch=set==Crest.Witch;
            bool finish=witch&&(hit.route==8||hit.route==16);
            float k=hit.charged?1.35f:finish?1.17f:1;
            V cut=hit.stroke.Mag>.3f?hit.stroke:Across(dir);
            int light=witch?peach:ice,rim=witch?rose:arctic;
            float clear=InFront(p,p,15*k);
            trail.Star(p,27*k,cut.Bearing,rim,.54f*flash);
            sparks.Star(p,17*k,cut.Bearing,champagne,clear*flash);
            sparks.Star(p,8*k,cut.Bearing+40,pearl,clear*flash);
            int count=hit.charged?9:finish?7:5;
            for(int i=0;i<count;i++){
                float f=(i+.5f)/count;
                float phase=M.Wrap(.618f*i+.17f*hit.route);
                float angle=(f-.5f)*(witch?285:177)+(phase-.5f)*35;
                V axis=V.Ray(dir.Bearing+angle,1);
                V normal=Across(axis);
                float spin=(i%2==0?1:-1)*(witch?1:.23f);
                V at=p+axis*(k*(4+away*(18+phase*37)))+normal*(k*spin*away*away*13);
                V spoke=Unit(axis+normal*(spin*away*.88f));
                float len=k*(1-t)*((witch?10:16)-phase*6);
                float opacity=alpha*(.79f+.21f*phase);
                V point=at+spoke*len,baseAt=at-spoke*len;
                float open=InFront(point,baseAt,5*k);
                if(witch){
                    // Each thorn unfurls into one pointed, two-sided petal.
                    V fold=at+normal*(spin*k*4);
                    trail.Band(baseAt,point,fold,fold,rose,wine,opacity,.85f*opacity,.78f);
                    sparks.Band(baseAt,point,fold,fold,i%3==0?champagne:rose,wine,open*opacity,open*opacity,.76f);
                    sparks.Thread(point,fold,1.25f,peach,open*opacity*.86f);
                }else{
                    trail.Thread(baseAt,point,4.5f,iris,.47f*opacity);
                    sparks.Facet(at,spoke*len,k*(1.2f+phase),i%4==0?champagne:pearl,rim,open*opacity);
                }
            }
            if(flash>.01f){
                V line=cut*(k*(12+14*away));
                sparks.Facet(p,line,2.3f*k,pearl,light,flash*InFront(p-line,p+line,3));
            }
        }
    }
}
