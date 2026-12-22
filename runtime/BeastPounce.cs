namespace Sakiko.Live {
    internal sealed partial class Motion {
        // The Rage set replaces only Dash Attack Slash. Its two lead-in
        // clips still belong to Beast, including when frenzy starts mid-run.
        static bool PounceLead(Clip c){
            return c.Feral&&(c.name=="Dash Attack Antic"||c.name=="Dash Attack Leap");
        }
        static bool PounceCut(Clip c){return c.Feral&&c.route==7;}
        static float PounceFury(Input u){
            return u.clip.crest==Crest.Rage||u.equipped==Crest.Rage?1:0;
        }
        // Load the hip on the last stride, then unroll it behind the
        // shoulder. Only the native motor translates the player in space.
        void PouncePrepare(ref Style q,Input u,bool air){
            bool launch=u.clip.name=="Dash Attack Leap";
            float t=M.Sat(u.frame/u.clip.Count),fury=PounceFury(u);
            float sink=launch?1:Ramp(t,-.17f,.81f);
            float push=launch?Ramp(t,-.04f,.59f):0;
            float heel=launch?Ramp(t,.08f,.79f):0;
            float draw=launch?Ramp(t,.08f,.82f):0;
            float arch=launch?Accent(t,.03f,.51f,1):0;
            // Finish the compression while the front boot still bears weight.
            // The shoulders break forward before the rear toe clears the floor.
            q.pounce=heel;
            q.shift=new V(3+2*sink+5*push,5+16*sink-19*push-2*arch);
            q.lean=21+(20+2*fury)*sink+(40+fury)*push;
            if(air)q.lean+=(4-fury)*heel;
            q.skew=-6-9*sink+7*draw;
            q.eye=-.19f-.28f*sink+.29f*draw;
            q.look=(-.86f+.09f*push)*q.lean+5*q.eye;
            // Leave the basket below the cheek as the shoulder comes across.
            q.grip=new V(12+4*sink+8*draw,27-13*sink-3*draw);
            q.angle=14-34*sink-27*draw;
            q.wind=27-8*sink+(20+2*fury)*push;
            q.lift=4-2*sink+11*heel;
            q.flare=10+3*sink+5*heel;
            q.free=-8-4*sink-6*push;
            if(launch){
                q.left=new V(-39-(37+2*fury)*heel,4+(56+3*fury)*heel);
                q.right=new V(31-22*push,7+29*push+5*arch);
                q.lt=16+44*heel;q.rt=-3-12*push;
            }else if(air){
                q.left=new V(-35-4*sink,19-6*sink);q.lt=21;
                q.right=new V(23+8*sink,22-8*sink);q.rt=-4;
            }else{
                q.left=new V(-30-9*sink,0);q.right=new V(25+6*sink,0);
                q.lt=9+7*sink;q.rt=-3;
            }
            jump.twist=-.41f*sink-.19f*push;
            // Lining starts moving with the hip. The free edge takes the
            // load later, when the trailing boot has already left the floor.
            clothBeat=-.46f*sink+(.98f+.13f*fury)*push;
            clothLoad=.13f*sink+.62f*heel;
        }
        void PounceStrike(ref Style q,Input u,bool air){
            float t=edge.tick,fury=PounceFury(u);
            float cut=Ramp(t,0,1.29f);
            float rip=Accent(t,.55f,1.86f,3.40f);
            float brake=Ramp(t,1.83f,3.53f);
            float settle=Ramp(t,2.46f,4.66f);
            float reach=1-brake;
            float trail=Accent(t,1.85f,3.06f,4.52f);
            float intensity=1+.15f*fury;
            // Hold the line through BOTH measured DashStab rims (1.27,
            // 1.94). The lead knee opens before the trailing boot drops.
            float heel=1-Ramp(t,2.03f,3.72f);
            q.pounce=air?heel:0;
            q.shift=new V(10+2*rip-9*brake,2+4*cut+2*rip-4*settle);
            q.lean=81+3*fury+2*rip-(52+3*fury)*brake-19*settle;
            // Meet the leap at 85 / 87 degrees and release with the rear
            // boot. The last push stops short of pitching past horizontal.
            if(air)q.lean+=(4-fury)*heel;
            q.skew=-8+19*cut-15*brake+4*settle;
            q.eye=-.18f+.53f*cut+.24f*rip-.49f*settle;
            q.look=(-.86f+.09f*reach)*q.lean+5*q.eye;
            q.wind=(39+2*fury)*reach+14*brake-9*settle;
            q.lift=13+5*rip+3*trail-10*settle;
            q.flare=18+4*rip+4*trail-13*settle;
            q.free=-18-3*rip+10*settle;
            q.angle=18;
            thrust=M.Sat(.55f*edge.pressure+.45f*reach);
            turnChest=.41f*(1-cut);
            float snap=Ramp(t,.02f,.91f);
            sleevePitch=54-34*snap+24*rip+35*brake+19*settle;
            elbowBias=8*(1-snap)-6*rip;
            reachTwist=2+6*rip+5*cut-4*brake;
            coverSteel=edge.plain.y< -24&&edge.plain.x<85;
            if(air){
                // Lead with the shoulder, keep the front knee under the
                // chest, and open that foot first when the descent starts.
                q.left=new V(-33-(43+2*fury)*heel,30+(30+3*fury)*heel+2*rip);
                q.right=new V(9+15*cut+4*brake,36-11*cut-6*jump.fall*brake);
                q.lt=23+37*heel+4*rip;q.rt=-15+19*cut+8*brake;
                AirBlend(ref q,ref jump.pose,settle);
            }else{
                // Contact with a slope can precede the end of the light.
                // Plant the feet on that tick without restarting the stroke.
                q.left=new V(-37+16*settle,0);q.right=new V(34-12*settle,0);
                q.lt=16*reach;q.rt=-3*reach;
                q.shift.y+=16*reach+3*brake;
                q.lean-=23*reach;
                q.look=-.79f*q.lean+5*q.eye;
            }
            jump.twist=M.Mix(-.60f+.98f*cut-.67f*trail,.38f*jump.rise-.30f*jump.fall,settle);
            clothBeat=intensity*(.52f*reach+.54f*rip-.82f*trail);
            clothLoad=intensity*(.75f*reach+.32f*rip+.49f*trail);
        }
    }
}
