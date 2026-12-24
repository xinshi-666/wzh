using UnityEngine;
using static HallKit;
using static ConcoursePlan;

// Horizontal range simulation against the same conservative footprints as the rover.
// The gate bank is a navigation boundary, including visually open passenger lanes.
public sealed partial class PassengerFlow
{
    public int SampleOccupants(Vector2[] positions){
        int n=0;
        foreach(var p in people){
            if(!p.root.gameObject.activeSelf || p.root.position.y<-.6f)continue;
            positions[n++]=Station.Flat(p.root.position);
        }
        return n;
    }
    public int Capacity=>people.Count;
}

public sealed class RangeScan
{
    public const int Count=180;
    public const float Radius=6f;
    readonly Vector2[] walkers;
    public readonly Vector2[] directions=new Vector2[Count];
    public readonly float[] distances=new float[Count];
    public readonly string[] hits=new string[Count];
    public int nearest {get;private set;}
    public float bearing {get;private set;}
    readonly GameObject plane;
    readonly Mesh mesh;
    readonly Material shader;
    readonly Vector3[] vertices=new Vector3[Count*7];
    readonly Color[] colors=new Color[Count*7];
    public static readonly Color Teal=RGB("36E4D1"),Amber=RGB("FFB649"),Coral=RGB("FF684F");
    public RangeScan(Station hall){
        walkers=new Vector2[hall.crowd.Capacity];
        plane=new GameObject("模拟测距 · 平面投影");
        plane.layer=14;
        mesh=new Mesh{name="扫描投影"};mesh.MarkDynamic();
        shader=new Material(Resources.Load<Shader>("ScanOverlay"));
        HallKit.RenderMesh(plane.transform,mesh,shader,14);
        var triangles=new int[9*Count];
        for(int i=0;i<Count;i++){
            float angle=i*Mathf.PI*2/Count;
            directions[i]=new Vector2(Mathf.Sin(angle),Mathf.Cos(angle));
            int v=7*i,t=9*i;
            triangles[t]=v;triangles[t+1]=v+1;triangles[t+2]=v+2;
            triangles[t+3]=v+3;triangles[t+4]=v+4;triangles[t+5]=v+5;
            triangles[t+6]=v+5;triangles[t+7]=v+4;triangles[t+8]=v+6;
        }
        mesh.vertices=vertices;mesh.triangles=triangles;
        mesh.bounds=new Bounds(Vector3.zero,new Vector3(13,1,13));
        plane.SetActive(false);
    }
    public void Dispose(){
        Object.Destroy(mesh);Object.Destroy(shader);Object.Destroy(plane);
    }
    public void Hide(){if(plane.activeSelf)plane.SetActive(false);}
    static bool Clip(float origin,float dir,float low,float high,ref float enter,ref float exit){
        if(Mathf.Abs(dir)<.00001f)return origin>=low && origin<=high;
        float a=(low-origin)/dir,b=(high-origin)/dir;
        enter=Mathf.Max(enter,Mathf.Min(a,b));exit=Mathf.Min(exit,Mathf.Max(a,b));
        return enter<=exit;
    }
    public static float Measure(ConcoursePlan plan,Vector2 pos,Vector2 dir,Vector2[] people,int n,out string tag){
        float range=Radius;
        tag=null;
        float enter=0,exit=Radius;
        Clip(pos.x,dir.x,-WallX+.14f,WallX-.14f,ref enter,ref exit);
        Clip(pos.y,dir.y,-EndZ+.15f,EndZ-.15f,ref enter,ref exit);
        if(exit<range){range=exit;tag="站厅边界";}
        foreach(var b in plan.blocks){
            enter=0;exit=range;
            if(Clip(pos.x,dir.x,b.area.xMin,b.area.xMax,ref enter,ref exit) &&
               Clip(pos.y,dir.y,b.area.yMin,b.area.yMax,ref enter,ref exit) && enter<range){
                range=enter;tag=b.label;
            }
        }
        const float radius=.27f;
        for(int i=0;i<n;i++){
            var delta=people[i]-pos;
            float along=Vector2.Dot(delta,dir);
            if(along<0 || along>range+radius)continue;
            float square=radius*radius-(delta.sqrMagnitude-along*along);
            if(square<0)continue;
            float first=Mathf.Max(0,along-Mathf.Sqrt(square));
            if(first<range){range=first;tag="乘客";}
        }
        return range;
    }
    public bool visible {get;private set;}
    public float eventRange {get;private set;}
    readonly bool[] eventHit=new bool[Count];

    // Require direct returns across the object and clear sight to its centre.
    // The label comes from the simulation, not from a real sensor classifier.
    public static bool InSight(ConcoursePlan plan,HallEvent item,Vector2 pos,Vector2[] people,int n,out float range){
        range=Radius;
        if(!item.Ready)return false;
        var delta=item.Center-pos;
        if(delta.sqrMagnitude>Radius*Radius || delta.sqrMagnitude<.01f)return false;
        if(item.Index==1){
            for(int i=0;i<n;i++)if((people[i]-item.Center).sqrMagnitude<1.44f)return false;
        }
        range=Measure(plan,pos,delta.normalized,people,n,out string first);
        if(first!=item.Target.label)return false;
        var across=new Vector2(-delta.y,delta.x).normalized;
        float edge=.36f*(Mathf.Abs(across.x)*item.Target.area.width+Mathf.Abs(across.y)*item.Target.area.height);
        for(int side=-1;side<=1;side+=2){
            Measure(plan,pos,(delta+across*(edge*side)).normalized,people,n,out string tag);
            if(tag!=first)return false;
        }
        return true;
    }
    public void Sample(Station hall){
        var pos=hall.Position;
        int n=hall.crowd.SampleOccupants(walkers);
        nearest=0;
        var item=hall.sceneEvent;
        int echoes=0;
        for(int i=0;i<Count;i++){
            distances[i]=Measure(hall.plan,pos,directions[i],walkers,n,out hits[i]);
            eventHit[i]=item.Active && hits[i]==item.Target.label;
            if(eventHit[i]){
                echoes++;
                hits[i]=item.Ready?"现场目标":"乘客";
            }
            if(distances[i]<distances[nearest])nearest=i;
        }
        visible=InSight(hall.plan,item,pos,walkers,n,out float range) && echoes>=3;
        eventRange=range;
    }
    public static readonly Color Signal=RGB("FA75CF");
    public Color Ink(int i)=>visible && eventHit[i]?Signal:distances[i]<1.25f?Coral:hits[i]=="乘客"?Amber:Teal;
    public void Project(Station hall){
        plane.SetActive(true);
        plane.transform.position=hall.rover.body.position+Vector3.up*.065f;
        var forward=hall.rover.laser.forward;
        bearing=Mathf.Atan2(forward.x,forward.z)*Mathf.Rad2Deg;
        for(int i=0;i<Count;i++){
            int j=(i+1)%Count,v=i*7;
            float angle=Mathf.Repeat(bearing-i*360f/Count,360);
            float trail=Mathf.Clamp01(1-angle/48);
            Vector3 a=Station.World(directions[i]),b=Station.World(directions[j]);
            float d=Mathf.Min(distances[i],distances[j]);
            vertices[v]=Vector3.zero;vertices[v+1]=a*d;vertices[v+2]=b*d;
            Color beam=Teal;beam.a=angle<2?.76f:.035f+trail*trail*.24f;
            colors[v]=colors[v+1]=colors[v+2]=beam;
            float width=hits[i]==null?.017f:.065f;
            vertices[v+3]=a*d;vertices[v+4]=b*d;
            vertices[v+5]=a*(d-width);vertices[v+6]=b*(d-width);
            Color rim=Ink(i);rim.a=hits[i]==null?.28f:.94f;
            colors[v+3]=colors[v+4]=colors[v+5]=colors[v+6]=rim;
        }
        mesh.vertices=vertices;mesh.colors=colors;
    }
}

public partial class MetroDemo
{
    RangeScan scan;
    bool scanning=true;
    float nextScan;
    void UpdateScan(){
        if(!scanning || run.State!=PatrolSession.Phase.Driving || inStudio || touring || watch || guiding ||
           paused || chart || library || fileView!=FileView.Closed){
            scan.Hide();nextScan=0;lastSample=-1;tracking=0;return;
        }
        if(Time.unscaledTime>=nextScan){
            scan.Sample(hall);
            float now=Time.unscaledTime;
            if(hall.sceneEvent.Active){
                if(now-lastSample>.3f)tracking=0;
                CheckEvent(lastSample<0?0:now-lastSample);
            }
            lastSample=now;nextScan=now+.08f;
        }
        scan.Project(hall);
    }
    void Radar(){
        if(guiding)return;
        if(Button(28,247,271,scanning?"关闭模拟扫描    L":"开启模拟扫描    L")){scanning=!scanning;nextScan=0;}
        if(!scanning)return;
        Plate(1130,142,282,358);
        Label(1151,150,249,"模拟测距    /    6 m    ·    前向",17,Accent);
        var center=new Vector2(1271,303);
        for(int i=0;i<3;i++){
            float r=36*(i+1);
            Vector2 prev=center+Vector2.up*r;
            for(int n=1;n<=48;n++){
                float angle=n*Mathf.PI/24;
                var p=center+new Vector2(Mathf.Sin(angle),Mathf.Cos(angle))*r;
                Line(prev,p,1,new Color(.37f,.67f,.7f,.34f));prev=p;
            }
        }
        var ahead=hall.Facing;
        Vector2 Local(Vector2 world)=>new Vector2(world.x*ahead.y-world.y*ahead.x,-Vector2.Dot(world,ahead));
        Line(center-Vector2.up*108,center+Vector2.up*108,1,Soft*.56f);
        Line(center-Vector2.right*108,center+Vector2.right*108,1,Soft*.56f);
        for(int i=0;i<RangeScan.Count;i++){
            if(scan.hits[i]==null)continue;
            Vector2 dot=center+Local(scan.directions[i])*scan.distances[i]*18;
            Box(dot.x-2,dot.y-2,4,4,scan.Ink(i));
        }
        float a=scan.bearing*Mathf.Deg2Rad;
        int beam=Mathf.RoundToInt(Mathf.Repeat(scan.bearing,360)/2)%RangeScan.Count;
        Line(center,center+Local(new Vector2(Mathf.Sin(a),Mathf.Cos(a)))*scan.distances[beam]*18,2,Accent);
        Box(center.x-4,center.y-4,8,8,Paper);
        int k=scan.nearest;
        Center(1136,418,270,33,scan.hits[k]==null?"范围内无目标":$"最近  {scan.hits[k]}    {scan.distances[k]:F2} m",18,scan.Ink(k),true);
        Center(1134,453,274,31,"青 设施   黄 乘客   红 近距   粉 事件",14,Soft);
    }
}
