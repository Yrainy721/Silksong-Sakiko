using System;

namespace Sakiko.Live {
    internal sealed partial class Motion {
        // The two rigid hand layers share a wrist. The shaft socket is
        // measured in that wrist's space in Skill_3_Loop. The sleeve follows
        // the same socket even when the gold frame scales in and out.
        float SongRelease {get{return M.Smooth((current.song-.012f)/.54f);}}
        public float Released {get{return Math.Max(SongRelease,FreeLace);}}
        public bool HasLyre {get{return Stowed&&current.song>=.04f&&current.song>current.mend&&current.song>current.page;}}
        // Retain the original 60% wrist contact and the instrument's centre.
        // The visible end of the rail continues around the curled fingers.
        static readonly V PostMiddle=new V(16.5f,-3);
        static readonly V PostLocal=V.Mix(new V(17.4375f,-8),new V(15,5),.60f);
        static readonly float PostAxis=new V(3,-16).Bearing;
        float LyreAngle {get{return -7+8*(1-M.Smooth(current.song))-4*current.tone+1.2f*current.gesture;}}
        // The hand is life-size through both fades. Keep the nearest string
        // clear at the smallest scale, even at maximum outward deflection.
        float LyreScale {get{return 1.16f+.04f*M.Smooth(current.song);}}
        const float FingerCurl=18f;
        V GripDrop {get{return Mat.Map(PostMiddle,new V(),LyreAngle,LyreScale).XY(PostLocal);}}
        // Spine's hand basis has its Y axis reversed on the character plane.
        float GripAngle {get{return LyreAngle+PostAxis+data.gripAxis;}}
        public V Support {get{return pose[skirtHand].XY(data.gripLocal);}}
        public Mat Instrument {
            get{return Mat.Map(PostLocal,Support,LyreAngle,LyreScale);}
        }
        void MusicGrip(){
            pose[data.cuffBone]=data.musicCuff.Then(pose[skirtHand]);
            data.layers[46].Skin(pose,new V());
            data.layers[47].Skin(pose,new V());
        }
        void StandingMelody(ref Style q,Input u){
            string n=u.clip.name;
            float f=u.frame,t=f/u.clip.Count;
            bool start=n=="Needolin Start"||n=="Needolin Prompted Start";
            bool end=n=="Needolin End",deep=n=="Needolin Deep End";
            bool hold=n=="Needolin Prompted Idle"||n=="Needolin Prompted Play End"||n=="Fast Travel Call";
            bool play=n=="Needolin Play"||n=="Needolin Play High"||n=="Needolin Play Low";
            bool turn=n=="Needolin Turn";
            float tone=n.Contains("High")?1:n.Contains("Low")?-1:0;
            float bow=deep?M.Smooth((f-9)/6.15f):0;
            float amount=start?M.Smooth((f+.12f)/4.9f):end?1-M.Smooth((t+.12f)/.94f):
                         deep?1-M.Smooth((f-10.1f)/4.1f):1;
            // Prompted Idle holds the instrument without repeated strumming.
            // Ease across the transition cells without replaying the pickup.
            float wave=play?M.Wave(2*t):deep?.48f*M.Wave(f/6)*(1-bow):0;
            float lift=play?M.Wave(t):turn?-Pulse(t):0;
            bool peak=n=="peak_needolin_look";
            bool windy=n=="Beastling Call Fail Windy"||u.clip.stage=="Hornet NeedolinWindy"||peak;
            if(peak){
                play=true;wave=M.Wave(f*.25f);lift=M.Wave(f*.125f);tone=.65f;
            }
            if(n=="Beastling Call Fail Windy"||n=="Beastling Call Fail"){
                // Sixteen reaction cells followed by a 12-cell High loop.
                // Use the embedded loop's own phase for a seamless return.
                tone=M.Smooth((f-11)/5f);
                lift=f<16?-Pulse(f/16):M.Wave((f-16)/12);
                wave=f<16?.55f*M.Wave(f/8):M.Wave((f-16)/6);
                if(windy)amount=1-M.Smooth((f-12)/3.7f);
            }else if(n=="Fast Travel Fail"){
                amount=1-M.Smooth((f-5.4f)/6.1f);bow=.48f*Pulse(t);
            }
            q.song=amount;q.gesture=wave;q.tone=tone;
            q.left=new V(NearSole,0);q.right=new V(FarSole,0);q.open=1;
            q.lean=amount*(3.3f-1.65f*tone+1.1f*lift)+14*bow;
            q.look=amount*(3.7f-7*tone-2*lift)+7*bow;
            q.shift=new V(amount*(.75f*lift-.85f)-1.8f*bow,4.7f*bow);
            q.skew=amount*(1.8f+1.35f*wave);
            q.eye=amount*(.52f-.55f*tone);
            q.shut=hold||start||turn||n=="Needolin StartCancelable"?0:
                   deep?.92f:amount*(play?.92f:.75f);
            q.wind=1.6f*lift+(windy?11:0);q.free=1;
            Carry(ref q,0,0,0);
            PlayLyre(ref q);
        }
        static void PlayLyre(ref Style q){
            float k=M.Smooth(q.song),lift=q.tone,pluck=q.gesture;
            // The elbow drives the sweep across the strings. Leave the
            // supporting wrist still while the other hand articulates.
            q.carry=1;
            q.armTop=M.Mix(q.armTop,87.6f-10.8f*pluck-1.45f*lift,k);
            q.armLow=M.Mix(q.armLow,.6f-7.35f*pluck-6*lift,k);
            q.angle=M.Mix(q.angle,-3.4f-6*pluck-7*lift,k);
        }
        void SupportLyre(ref V e,ref V h){
            float k=M.Smooth((current.song-.04f)/.82f);
            float rise=current.tone*3.2f;
            float rock=.55f*current.gesture;
            // Keep the crossbar within reach of the plucking glove. ProjectArm
            // still limits both bones. Any residual moves the lyre, not the hand.
            V post=new V(42.7f,-16.55f-rise+rock);
            V along=V.Ray(GripAngle,Scale);
            V offset=along*data.gripLocal.x+new V(along.y,-along.x)*data.gripLocal.y;
            e=V.Mix(e,new V(23.5f,-2.1f-rise*.62f+rock),k);
            h=V.Mix(h,post-offset,k);
        }
    }
}
