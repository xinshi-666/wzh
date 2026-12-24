using UnityEngine;
using static HallKit;
using static ConcoursePlan;

public sealed partial class PassengerFlow
{
    // Simulation timings, not measurements of Hangzhou Metro throughput.
    enum Service { None, Screen, Collect, Purchase, Read }
    public static bool ActiveLane(Bank b,int i)=>b.east>0?i==6||i==8:i==7;
    sealed class Portal
    {
        public Person owner;
        public float opening;
        readonly Transform[] leaves=new Transform[2];
        readonly Transform lamp;
        readonly int sign;
        public Portal(HallKit k,Bank b,int i){
            sign=b.side*b.east;
            float x=b.Lane(i),width=b.Gap(i)*.5f-.018f;
            for(int j=0;j<2;j++){
                int a=2*j-1;
                var pivot=leaves[j]=Node(k.root,"检票扇门",x+a*width,.55f,b.Z);
                k.Part(pivot,"Wing","588590",-a*width*.5f,0,0,width-.013f,.61f,.031f,PrimitiveType.Cube,Metal);
                k.Part(pivot,"Edge",White,-a*width*.5f,.24f,0,width-.015f,.031f,.035f);
            }
            lamp=k.Part(k.root,"验票通过",Green,x,1.12f,b.Z+sign*.54f,.11f,.016f,.18f,PrimitiveType.Cube,Glow);
            lamp.localPosition+=Vector3.right*(sign>0?-1:1)*(width+.108f);
        }
        public void Move(float dt){
            bool allow=owner!=null && owner.service!=Service.Read;
            opening=Mathf.MoveTowards(opening,allow?1:0,dt*3.5f);
            for(int j=0;j<2;j++)leaves[j].localRotation=Quaternion.Euler(0,(1-2*j)*sign*opening*90,0);
            lamp.gameObject.SetActive(allow);
        }
    }
    sealed class Kiosk
    {
        readonly Transform panel,ticket;
        readonly TextMesh title,detail;
        int state=-1;
        public Kiosk(HallKit kit,float z){
            panel=kit.Part(kit.root,"自动售票交易显示","173F54",10.915f,1.412f,z-.115f,.008f,.467f,.781f,PrimitiveType.Cube,Glow);
            title=kit.Text("",10.904f,1.49f,z-.115f,.094f,90);
            detail=kit.Text("",10.904f,1.317f,z-.115f,.057f,90,Green);
            ticket=kit.Part(kit.root,"单程票",Ivory,10.906f,.642f,z,.131f,.012f,.098f);
            Display(0);
        }
        public void Display(int next){
            if(next==state)return;
            state=next;
            panel.gameObject.SetActive(next>0);
            title.gameObject.SetActive(next>0);detail.gameObject.SetActive(next>0);
            ticket.gameObject.SetActive(next==3);
            title.text=next==1?"选择目的地":next==2?"请扫码支付":"请取票";
            detail.text=next==1?"单程票    /    1 张":next==2?"等待支付    ·    模拟":"出票成功    ↓";
        }
    }
    public bool AllLanesUsed=>flows.TrueForAll(path=>path.passed>=2);
    sealed class Checkpoint
    {
        public Transform tray;
        public Person owner;
    }
    readonly Checkpoint[] belts=new Checkpoint[2];
    readonly System.Collections.Generic.List<Path> flows=new();
    public int Screened {get;private set;}
    public int Sold {get;private set;}
    public int Entries {get;private set;}
    public int Exits {get;private set;}
    public int Waiting {get;private set;}
    public bool Checking=>belts[0].owner!=null;
    public bool Buying=>people.Exists(p=>p.path.side==1 && p.service==Service.Purchase);
    public bool Passing=>flows.Exists(p=>p.side==1 && p.search>0 && p.portal.opening>.9f);
    Checkpoint Belt(Path path)=>belts[path.side>0?0:1];
    void BuildFlows()
    {
        foreach(var b in Banks){
            int s=b.side;
            Vector3 At(float x,float z,float y=0)=>new Vector3(x,y,s*z);
            if(b.east>0){
                var belt=belts[s>0?0:1]=new Checkpoint{tray=Node(parent,"行李托盘")};
                kit.Part(belt.tray,"Bin","8599AA",0,0,0,.55f,.073f,.45f);
                kit.Part(belt.tray,"Carry-on","594439",0,.142f,0,.421f,.245f,.319f);
                kit.Part(belt.tray,"Strap",Charcoal,0,.145f,0,.057f,.25f,.327f);
                foreach(int lane in new[]{6,8}){
                    bool buy=lane==8;
                    // Only A03 and D03 serve this sample stream. D02 is offline in the exercise.
                    float z=28+s*1.37f;
                    float x=b.Lane(lane);
                    var path=new Path(At(6.16f,37.56f),At(6.16f,35.64f),At(7.34f,34.92f),
                        At(7.34f,33.04f),At(6.25f,32.27f),At(7.36f,31.12f),
                        buy?At(9.47f,z):At(7.32f,28.4f),buy?At(10.39f,z):At(x,25.91f),
                        At(x,24.24f),At(x,22.06f),At(x,19.68f),At(3.5f,16.87f),
                        At(1.86f,15.45f),At(1.86f,7.7f,-3));
                    path.search=path.Distance(1);path.collect=path.Distance(4);
                    path.reader=path.Distance(9);
                    if(buy){path.machine=path.Distance(7);path.kiosk=new Kiosk(kit,s*z);}
                    if(buy)AddStream(path,b,lane,path.search-.94f,path.machine,path.reader-3.2f,path.reader+6.4f);
                    else AddStream(path,b,lane,path.search,path.search-1.88f,path.Distance(5)+.38f,
                        path.reader,path.reader-4.5f,path.reader+3.1f,path.length-4.5f,path.length-1.15f);
                }
            }else{
                float x=b.Lane(7);
                var path=new Path(At(-1.86f,7.7f,-3),At(-1.86f,15.45f),At(-3.5f,16.9f),
                    At(x,19.94f),At(x,25),At(-8.62f,31),At(-8.62f,35.22f),At(-8.62f,37.4f,1.11f));
                path.reader=path.Distance(3);
                AddStream(path,b,7,path.reader,path.reader-1.2f,2,6,9,path.reader+3,path.reader+7,path.reader+11);
            }
        }
    }
    void AddStream(Path path,Bank b,int lane,params float[] starts){
        path.side=b.side;path.portal=new Portal(kit,b,lane);flows.Add(path);
        for(int i=0;i<starts.Length;i++){
            var p=Make(people.Count);
            p.rank=i;p.path=path;p.velocity=b.east>0?1.07f:1.13f;p.start=starts[i];
            p.phone=kit.Part(p.elbows[1],"票卡",path.machine>0?White:Black,0,-.339f,.024f,.079f,.125f,.017f);
            people.Add(p);
        }
    }
    public void Set(int density){
        Density=density;VisibleCount=Screened=Sold=Entries=Exits=Waiting=0;
        foreach(var path in flows){path.passed=0;path.kiosk?.Display(0);path.portal.owner=null;path.portal.Move(1);}
        foreach(var belt in belts){belt.owner=null;belt.tray.gameObject.SetActive(false);}
        foreach(var p in people){
            p.arc=p.start;p.remaining=0;p.service=Service.None;p.walking=true;p.stance=0;
            p.phone.gameObject.SetActive(false);
            bool show=density==2 || density==1 && p.rank%3==0;
            p.root.gameObject.SetActive(show);
            if(!show)continue;
            VisibleCount++;
            var pos=p.path.At(p.arc,out var heading);
            StopAt(p,p.arc-.01f,p.arc);
            p.stance=p.service==Service.None?0:1;
            Pose(p,pos,heading);Gesture(p);
        }
    }
    // Stop before crossing the event distance, even at a low frame rate.
    bool StopAt(Person p,float old,float next){
        Path route=p.path;
        bool Cross(float at)=>at>=0 && old<at && next>=at;
        if(Cross(route.search)){
            if(Belt(route).owner!=null)return false;
            Belt(route).owner=p;p.service=Service.Screen;p.remaining=1.45f;p.arc=route.search;
        }else if(Cross(route.collect)){
            p.service=Service.Collect;p.remaining=.85f;p.arc=route.collect;
        }else if(Cross(route.machine)){
            p.service=Service.Purchase;p.remaining=6.8f;p.arc=route.machine;
        }else if(Cross(route.reader)){
            if(route.portal.owner!=null || route.portal.opening>.01f)return false;
            route.portal.owner=p;p.service=Service.Read;p.remaining=.91f;p.arc=route.reader;
        }else p.arc=next;
        return true;
    }
    void Gesture(Person p){
        var action=p.service;
        bool buy=action==Service.Purchase,scan=action==Service.Read;
        bool paying=buy && p.remaining<4.25f && p.remaining>=1.6f;
        p.phone.gameObject.SetActive(scan || paying);
        if(buy)p.path.kiosk.Display(p.remaining>=4.25f?1:paying?2:3);
        if(action==Service.None)return;
        float s=p.stance;
        Vector3 forward=buy?Vector3.right:new Vector3(0,0,p.path.side*(action==Service.Collect||p.path.search<0?1:-1));
        p.root.rotation=Quaternion.Slerp(p.root.rotation,Quaternion.LookRotation(forward),s);
        p.head.localRotation=Quaternion.Euler(buy?5:19,0,0);
        float angle=buy?(p.remaining<1.6f?-20:paying?-69:-82+5*Mathf.Sin(5*p.remaining)):scan?-45:-31;
        if(buy){
            float lean=p.remaining<1.6f?24:5;
            p.chest.localRotation=Quaternion.Euler(lean,0,0);
            p.head.localRotation=Quaternion.Euler(lean*.55f,0,0);
        }
        int arm=action==Service.Collect?0:1;
        p.arms[arm].localRotation=Quaternion.Euler(angle*s,0,0);
        p.elbows[arm].localRotation=Quaternion.Euler(-32*s,0,0);
    }
    void Stand(Person p,float dt){
        p.walking=false;p.stance=Mathf.MoveTowards(p.stance,1,dt*6);
        p.path.At(p.arc,out var heading);
        Pose(p,p.root.position,heading);
        Gesture(p);
        if(p.service==Service.None){Waiting++;return;}
        p.remaining-=dt;
        if(p.remaining>0)return;
        if(p.service==Service.Collect){Screened++;Belt(p.path).owner=null;}
        if(p.service==Service.Purchase){Sold++;p.path.kiosk.Display(0);}
        p.service=Service.None;p.phone.gameObject.SetActive(false);
    }
    bool Blocked(Person p,Vector3 pos,float next){
        foreach(var other in people){
            if(other==p || !other.root.gameObject.activeSelf)continue;
            if(other.path==p.path){
                float gap=(other.arc-next+p.path.length)%p.path.length;
                if(gap<.91f)return true;
            }else if(other.path.side==p.path.side && (other.root.position-pos).sqrMagnitude<.81f){
                // Only yield to traffic ahead, so a merging pair cannot wait on each other.
                if((other.root.position-pos).sqrMagnitude<(other.root.position-p.root.position).sqrMagnitude)return true;
            }
        }
        return false;
    }
    public void Tick(float dt,Vector3 rover){
        if(Density==0)return;
        Waiting=0;
        foreach(var route in flows)route.portal.Move(dt);
        foreach(var p in people){
            if(!p.root.gameObject.activeSelf)continue;
            var path=p.path;
            if(p.service!=Service.None || path.portal.owner==p && path.portal.opening<1){
                Stand(p,dt);continue;
            }
            float next=(p.arc+dt*p.velocity)%path.length;
            var pos=path.At(next,out var dir);
            float az=Mathf.Abs(pos.z);
            float weight=Mathf.Clamp01(Mathf.Min((az-22.4f)/1.2f,(32.45f-az)/1.1f));
            float dx=pos.x-rover.x;
            float yield=Mathf.SmoothStep(0,1,Mathf.Clamp01((2.15f-Mathf.Abs(pos.z-rover.z))/1.12f));
            if(path.machine<0 || Mathf.Abs(next-path.machine)>1.1f)
                pos.x+=weight*yield*(dx>=0?1:-1)*Mathf.Max(0,1.1f-Mathf.Abs(dx));
            if((pos-rover).sqrMagnitude<.88f*.88f || Blocked(p,pos,next) || !StopAt(p,p.arc,next)){
                Stand(p,dt);continue;
            }
            if(p.service!=Service.None)pos=path.At(p.arc,out dir);
            p.walking=p.service==Service.None;
            p.stance=Mathf.MoveTowards(p.stance,0,dt*5);
            Pose(p,pos,dir);
            if(path.portal.owner==p && p.arc>path.reader+2.03f){
                path.portal.owner=null;path.passed++;
                if(path.search<0)Exits++;else Entries++;
            }
        }
        foreach(var belt in belts){
            var p=belt.owner;
            belt.tray.gameObject.SetActive(p!=null);
            if(p==null)continue;
            float progress=Mathf.InverseLerp(p.path.search,p.path.collect,p.arc);
            belt.tray.position=new Vector3(5.96f,.867f,p.path.side*Mathf.Lerp(35.04f,32.96f,progress));
        }
    }
}
