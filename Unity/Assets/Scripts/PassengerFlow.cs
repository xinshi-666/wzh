using UnityEngine;
using System.Collections.Generic;
using static HallKit;
using static UnityEngine.PrimitiveType;

// Scripted movement for comparing visibility, not a calibrated crowd or evacuation model.
public sealed class PassengerFlow
{
    sealed class Path
    {
        public Vector3[] nodes;
        public float length;
        public Path(params Vector3[] nodes)
        {
            this.nodes=nodes;
            for(int i=1;i<nodes.Length;i++)length+=Vector3.Distance(nodes[i],nodes[i-1]);
        }
        public Vector3 At(float distance,out Vector3 forward)
        {
            for(int i=1;i<nodes.Length;i++){
                Vector3 delta=nodes[i]-nodes[i-1];
                float size=delta.magnitude;
                if(distance<=size || i==nodes.Length-1){
                    forward=new Vector3(delta.x,0,delta.z).normalized;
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
        public Transform root,torso;
        public Transform[] arms=new Transform[2],thighs=new Transform[2],legs=new Transform[2];
        public int rank;
        public Path path;
        public float arc,velocity,scale;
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
        foreach(var b in ConcoursePlan.Banks){
            int s=b.side;
            if(b.east>0) {
                Add(new Path(
                    new Vector3(7.34f,1.11f,37.4f*s),new Vector3(7.34f,0,35.22f*s),
                    new Vector3(7.34f,0,32.3f*s),new Vector3(b.Lane(6),0,25*s),new Vector3(b.Lane(6),0,19.7f*s),
                    new Vector3(3.5f,0,16.87f*s),new Vector3(1.86f,0,15.45f*s),
                    new Vector3(1.86f,-3,7.7f*s)),9,1.02f);
            }else{
                Add(new Path(
                    new Vector3(-1.86f,-3,7.7f*s),new Vector3(-1.86f,0,15.45f*s),
                    new Vector3(-3.5f,0,16.9f*s),new Vector3(b.Lane(7),0,19.62f*s),
                    new Vector3(b.Lane(7),0,25*s),new Vector3(-8.62f,0,31*s),
                    new Vector3(-8.62f,0,35.22f*s),new Vector3(-8.62f,1.11f,37.4f*s)),9,1.12f);
            }
        }
        Set(1);
    }
    void Add(Path path,int n,float speed)
    {
        for(int j=0;j<n;j++){
            int id=people.Count;
            Person p=Make(id);
            p.rank=j;p.path=path;p.velocity=speed;
            p.arc=((j+.34f)/n*path.length+id/9*1.43f)%path.length;
            people.Add(p);
            Pose(p,p.path.At(p.arc,out Vector3 heading),heading);
        }
    }
    Person Make(int i)
    {
        var p=new Person{root=Node(parent,"乘客 "+i),scale=.935f+(i*23%13)*.009f};
        string coat=Coat[(i*5+i/9)%Coat.Length],pants=Pant[i%5],skin=Skin[i%4];
        p.root.localScale=Vector3.one*p.scale;
        kit.Shadow(p.root,1.11f,.88f);
        p.torso=Node(p.root,"Pelvis",0,.88f,0);
        kit.Part(p.torso,"Coat",coat,0,.287f,0,.409f,.676f,.272f,Capsule);
        kit.Part(p.torso,"Shoulders",coat,0,.493f,0,.462f,.191f,.241f,Sphere);
        kit.Part(p.torso,"Neck",skin,0,.612f,0,.111f,.154f,.11f,Cylinder);
        kit.Part(p.torso,"Head",skin,0,.755f,.022f,.197f,.257f,.219f,Sphere);
        kit.Part(p.torso,"Hair","26242B",0,.815f,-.001f,.217f,.193f,.235f,Sphere);
        kit.Part(p.torso,"Hair","282630",0,.75f,-.059f,.194f,i%3==1?.38f:.15f,.134f,Sphere);
        if(i%3!=1){
            kit.Part(p.torso,"Backpack",i%2==1?"6C533A":"213346",0,.305f,-.15f,.345f,.476f,.195f,Capsule);
            kit.Part(p.torso,"Pocket",Edge,0,.251f,-.227f,.257f,.159f,.056f,Sphere);
        }
        for(int m=0;m<2;m++){
            float a=m==0?-1:1;
            var upper=Node(p.torso,"Shoulder",a*.209f,.486f,0);
            p.arms[m]=upper;
            kit.Part(upper,"Sleeve",coat,a*.026f,-.144f,0,.119f,.365f,.128f,Capsule);
            kit.Part(upper,"Sleeve",coat,a*.03f,-.388f,.037f,.097f,.31f,.102f,Capsule).localRotation=Quaternion.Euler(-13,0,0);
            kit.Part(upper,"Hand",skin,a*.031f,-.551f,.081f,.084f,.157f,.092f,Sphere);
            var hip=Node(p.torso,"Hip",a*.092f,.009f,0);
            p.thighs[m]=hip;
            kit.Part(hip,"Trouser",pants,0,-.186f,0,.175f,.555f,.202f,Capsule);
            var knee=Node(hip,"Knee",0,-.406f,0);
            p.legs[m]=knee;
            kit.Part(knee,"Trouser",pants,0,-.185f,0,.14f,.49f,.16f,Capsule);
            kit.Part(knee,"Shoe",i%2==0?"C2C4C4":"1B2328",0,-.414f,.049f,.153f,.119f,.294f,Sphere);
        }
        return p;
    }
    static void Pose(Person p,Vector3 v,Vector3 facing)
    {
        p.root.SetPositionAndRotation(v,Quaternion.LookRotation(facing));
        float u=p.arc*4.92f;
        p.torso.localPosition=Vector3.up*(.883f+.018f*Mathf.Abs(Mathf.Sin(u)));
        for(int i=0;i<2;i++){
            float a=i==0?1:-1;
            float step=a*Mathf.Sin(u);
            p.arms[i].localRotation=Quaternion.Euler(-14*step,0,0);
            p.thighs[i].localRotation=Quaternion.Euler(22*step-4,0,0);
            p.legs[i].localRotation=Quaternion.Euler(7+Mathf.Max(0,a*Mathf.Cos(u))*27,0,0);
        }
    }
    public void Set(int density)
    {
        Density=density;VisibleCount=0;
        foreach(var p in people){
            // Redistribute a newly selected stream before it moves, so agents
            // returning from the sparse mode do not share the same start pose.
            p.arc=((p.rank+.34f)/9*p.path.length+people.IndexOf(p)/9*1.43f)%p.path.length;
            Pose(p,p.path.At(p.arc,out var heading),heading);
            bool show=density==2 || (density==1 && p.rank%3==0);
            p.root.gameObject.SetActive(show);
            if(show)VisibleCount++;
        }
    }
    public void Tick(float dt,Vector3 rover)
    {
        if(Density==0)return;
        foreach(var p in people){
            if(!p.root.gameObject.activeSelf)continue;
            float next=(p.arc+dt*p.velocity)%p.path.length;
            Vector3 pos=p.path.At(next,out var dir);
            // In the open forecourt an approaching passenger can step around
            // a stationary robot. Never side-step into a gate or an X-ray unit.
            float az=Mathf.Abs(pos.z);
            float weight=Mathf.Clamp01(Mathf.Min((az-22.4f)/1.2f,(32.55f-az)/1.15f));
            float dx=pos.x-rover.x;
            float yield=Mathf.SmoothStep(0,1,Mathf.Clamp01((2.15f-Mathf.Abs(pos.z-rover.z))/1.12f));
            pos.x+=weight*yield*(dx>=0?1:-1)*Mathf.Max(0,1.1f-Mathf.Abs(dx));
            if((pos-rover).sqrMagnitude<.88f*.88f)continue;
            bool occupied=false;
            foreach(var other in people){
                if(other==p || other.path!=p.path || !other.root.gameObject.activeSelf)continue;
                float gap=(other.arc-next+p.path.length)%p.path.length;
                if(gap<.89f){occupied=true;break;}
            }
            if(occupied)continue;
            p.arc=next;
            Pose(p,pos,dir);
        }
    }
    public bool Occupied(Vector3 pos,Vector3 velocity)
    {
        if(Density==0)return false;
        foreach(var p in people){
            if(!p.root.gameObject.activeSelf)continue;
            Vector3 delta=p.root.position-pos;
            if(delta.sqrMagnitude<.9f*.9f)return true;
            if(delta.sqrMagnitude>12 || velocity.sqrMagnitude<.001f)continue;
            Vector3 relative=p.root.forward*p.velocity-velocity;
            float t=Mathf.Clamp(-Vector3.Dot(delta,relative)/Mathf.Max(.001f,relative.sqrMagnitude),0,1.15f);
            if((delta+relative*t).sqrMagnitude<1.01f && Vector3.Dot(delta,velocity)>0)return true;
        }
        return false;
    }
}
