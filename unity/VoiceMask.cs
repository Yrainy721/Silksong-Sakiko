using System;

namespace Sakiko.Voices {
    // Slot numbers are stable across bank reloads. C# masks a long shift by
    // 63, so the second word must never alias a missing or duplicate low ID.
    internal struct CueMask : IEquatable<CueMask> {
        readonly ulong low,high;
        CueMask(ulong lo,ulong hi){low=lo;high=hi;}
        public static implicit operator CueMask(long original){return new CueMask(unchecked((ulong)original),0);}
        internal static CueMask Bit(int i){
            if(i<0||i>=128)throw new ArgumentOutOfRangeException("i");
            return i<64?new CueMask(1UL<<i,0):new CueMask(0,1UL<<(i-64));
        }
        internal bool Has(int i){
            return i>=0&&i<128&&(i<64?(low&(1UL<<i))!=0:(high&(1UL<<(i-64)))!=0);
        }
        public static CueMask operator &(CueMask a,CueMask b){return new CueMask(a.low&b.low,a.high&b.high);}
        public static CueMask operator |(CueMask a,CueMask b){return new CueMask(a.low|b.low,a.high|b.high);}
        public static CueMask operator ~(CueMask a){return new CueMask(~a.low,~a.high);}
        public static bool operator ==(CueMask a,CueMask b){return a.low==b.low&&a.high==b.high;}
        public static bool operator !=(CueMask a,CueMask b){return !(a==b);}
        public bool Equals(CueMask other){return this==other;}
        public override bool Equals(object obj){return obj is CueMask&&Equals((CueMask)obj);}
        public override int GetHashCode(){return low.GetHashCode()*397^high.GetHashCode();}
    }
}
