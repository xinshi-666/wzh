using UnityEngine;
using System.Collections.Generic;
using static HallKit;


// Scripted movement for comparing visibility, not a calibrated crowd or evacuation model.
public sealed partial class PassengerFlow
{
    sealed class Path
    {
        public Vector3[] nodes;
        public float length;
        public int side;
        public float search=-1,collect=-1,machine=-1,reader;
        public Portal portal;
        public int passed;
        public Kiosk kiosk;
        public float Distance(int index){
            float result=0;
            for(int i=1;i<=index;i++)result+=Vector3.Distance(nodes[i-1],nodes[i]);
            return result;
        }
        public Path(params Vector3[] nodes)
        {
            this.nodes=nodes;
            for(int i=1;i<nodes.Length;i++)length+=Vector3.Distance(nodes[i],nodes[i-1]);
        }
        static Vector3 Flat(Vector3 v)=>new Vector3(v.x,0,v.z).normalized;
        public Vector3 At(float distance,out Vector3 forward)
        {
            for(int i=1;i<nodes.Length;i++){
                Vector3 delta=nodes[i]-nodes[i-1];
                float size=delta.magnitude;
                if(distance<=size || i==nodes.Length-1){
                    // Blend heading only. Keep the centreline through gates unchanged.
                    forward=Flat(delta);
                    const float radius=.46f;
                    if(distance<radius && i>1)
                        forward=Vector3.Slerp(Flat(nodes[i-1]-nodes[i-2]),forward,.5f+.5f*distance/radius);
                    else if(size-distance<radius && i+1<nodes.Length)
                        forward=Vector3.Slerp(forward,Flat(nodes[i+1]-nodes[i]),.5f-.5f*(size-distance)/radius);
                    return nodes[i-1]+delta*Mathf.Clamp01(distance/size);
                }
                distance-=size;
            }
            forward=Vector3.forward;
            return nodes[0];
        }
    }
    sealed class Person
    {
        public Transform root,torso,chest,head;
        public Transform[] elbows=new Transform[2],feet=new Transform[2];
        public Transform[] arms=new Transform[2],thighs=new Transform[2],legs=new Transform[2];
        public int rank;
        public Path path;
        public float arc,velocity,scale,start,remaining,stance;
        public Service service;
        public bool walking;
        public Transform phone;
    }
    readonly List<Person> people=new List<Person>();
    readonly HallKit kit;
    readonly Transform parent;
    static readonly string[] Coat={"355374","A4725C","6C7887","1B293F","DED4BD","865064","457276","4F6259","BC9863"};
    static readonly string[] Pant={"283343","3E4852","26292F","4C5F70","353735"};
    static readonly string[] Skin={"E7BFA2","E1B093","D59E80","DDB099"};
    public int Density {get;private set;}=1;
    public int VisibleCount {get;private set;}
    public string Mode => Density==0?"空场":Density==1?"平峰模拟":"高峰模拟";
    public PassengerFlow(HallKit k)
    {
        kit=k; parent=Node(k.root,"模拟客流 · 分向通行");
        BuildFlows();
        Set(1);
    }
    // Distance-based gait: the support foot travels back at the walking speed.
    // Solve two equal-length links for each ankle and keep the sole level in stance.
    // Match the two tread grids in StationFacilities. The flanking stair
    // runs are static in this model. The sole centre leads the ankle by 47 mm.
    static Vector2 StairFoot(float progress,int foot,float pitch,float rise,float scale)
    {
        float from=2*Mathf.Floor((progress-foot+.5f)*.5f)+foot;
        float swing=Mathf.Clamp01(progress-from-.5f);
        float reach=Mathf.SmoothStep(0,1,swing);
        float clearance=.174f*Mathf.Sin(Mathf.PI*swing);
        float forward=(from+2*reach-progress)*pitch/scale-.047f;
        float height=((from+2*reach-progress)*rise+clearance+.009f)/scale;
        return new Vector2(forward,height);
    }
    static void Pose(Person p,Vector3 v,Vector3 facing)
    {
        facing.y=0;
        float az=Mathf.Abs(v.z);
        bool entrance=az>34;
        float pitch=entrance?.29f:.35f;
        float rise=entrance?.15f:.14f;
        float grid=(az-(entrance?35.11f:15.125f))/pitch;
        float direction=Mathf.Sign(v.z*facing.z);
        float stairs=entrance && v.x>0?0:Mathf.SmoothStep(0,1,entrance?(az-34.55f)/.56f:(15.73f-az)/.605f);
        // Follow the slope only on the actual steps; the approach is level.
        if(stairs>0)v.y=rise*(entrance?Mathf.Max(0,grid):Mathf.Min(0,grid));
        p.root.SetPositionAndRotation(v,Quaternion.LookRotation(facing));
        float cycle=Mathf.Repeat(p.arc/(1.08f*p.scale)+p.rank*.193f,1);
        float angle=cycle*2*Mathf.PI;
        float sway=Mathf.Sin(angle);
        float pelvis=Mathf.Lerp(.844f-.023f*Mathf.Cos(2*angle),.748f,stairs);
        p.torso.localPosition=new Vector3(.021f*sway,pelvis,0);
        p.chest.localRotation=Quaternion.Euler(3,5*Mathf.Cos(angle),-1.8f*sway);
        p.head.localRotation=Quaternion.Euler(-2,-4*Mathf.Cos(angle)+4*Mathf.Sin(p.arc*.92f),0);
        for(int i=0;i<2;i++){
            float phase=Mathf.Repeat(cycle+i*.5f,1);
            float swing=Mathf.Max(0,phase*2-1);
            float lift=Mathf.Sin(Mathf.PI*swing);
            float z=phase<.5f?.27f-phase*1.08f:Mathf.SmoothStep(-.27f,.27f,swing);
            float ankle=.092f*lift;
            if(stairs==0){z*=1-p.stance;ankle*=1-p.stance;lift*=1-p.stance;}
            if(stairs>0){
                var foot=StairFoot(grid*direction,i,pitch,direction*rise,p.scale);
                z=Mathf.Lerp(z,foot.x,stairs);
                ankle=Mathf.Lerp(ankle,foot.y,stairs);
            }
            float drop=pelvis-.07f-ankle;
            float bend=Mathf.Acos(Mathf.Clamp01(Mathf.Sqrt(z*z+drop*drop)/.812f))*Mathf.Rad2Deg;
            float hip=-Mathf.Atan2(z,drop)*Mathf.Rad2Deg-bend;
            p.thighs[i].localRotation=Quaternion.Euler(hip,0,0);
            p.legs[i].localRotation=Quaternion.Euler(2*bend,0,0);
            p.feet[i].localRotation=Quaternion.Euler(9*lift*(1-stairs)-hip-2*bend,0,0);
            p.arms[i].localRotation=Quaternion.Euler(16*z/.27f+3,0,i==0?-3:3);
            p.elbows[i].localRotation=Quaternion.Euler(-16+15*z,0,0);
        }
    }
    public bool CheckFooting()
    {
        // Exercise both stair directions and both feet, then restore the crowd.
        bool valid=true;
        foreach(var p in people){
            for(float d=.025f;d<p.path.length;d+=.11f){
                var pos=p.path.At(d,out var heading);
                p.path.At(d+.02f,out var nextHeading);
                if(Vector3.Angle(heading,nextHeading)>6)valid=false;
                float az=Mathf.Abs(pos.z);
                if(az>15.12f && (az<35.3f || pos.x>0))continue;
                Pose(p,pos,heading);
                foreach(var foot in p.feet){
                    var sole=foot.TransformPoint(0,-.07f,.047f);
                    float grid=az>34?(Mathf.Abs(sole.z)-35.11f)/.29f:(Mathf.Abs(sole.z)-15.125f)/.35f;
                    float y=Mathf.Round(grid)*(az>34?.15f:.14f);
                    if(sole.y<y-.018f)valid=false;
                }
            }
        }
        Set(Density);
        return valid;
    }
    public bool Occupied(Vector3 pos,Vector3 velocity)
    {
        if(Density==0)return false;
        foreach(var p in people){
            if(!p.root.gameObject.activeSelf)continue;
            Vector3 delta=p.root.position-pos;
            if(delta.sqrMagnitude<.9f*.9f)return true;
            if(delta.sqrMagnitude>12 || velocity.sqrMagnitude<.001f)continue;
            Vector3 relative=(p.walking?p.root.forward*p.velocity:Vector3.zero)-velocity;
            float t=Mathf.Clamp(-Vector3.Dot(delta,relative)/Mathf.Max(.001f,relative.sqrMagnitude),0,1.15f);
            if((delta+relative*t).sqrMagnitude<1.01f && Vector3.Dot(delta,velocity)>0)return true;
        }
        return false;
    }
}
