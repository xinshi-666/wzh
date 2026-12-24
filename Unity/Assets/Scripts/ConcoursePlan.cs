using System;
using System.Collections.Generic;
using UnityEngine;

// X is east, Z is north. 1 Unity unit = 1 m in this illustrative reconstruction.
// Only the reported gate totals, functional relationships and features are sourced.
// Positions, lane allocation and walking speeds are configurable simulation values.
public sealed class ConcoursePlan
{
    public const float GateZ=21, WallX=12, EndZ=38, RoverRadius=.61f;
    public const float Body=.18f, NormalGap=.62f, WideGap=1.05f;
    public static readonly float[] Columns={ -31,-25,-17.9f,-4.6f,0,4.6f,17.9f,25,31 };

    public readonly struct Bank
    {
        public readonly int side, east;
        public Bank(int side,int east) { this.side=side; this.east=east; }
        public string Letter => side>0 ? (east>0?"A":"B") : (east>0?"D":"C");
        public int Count => east>0 ? 9 : 10;
        public bool Wide(int i) => i==0 || (east<0 && i==Count-1);
        public bool Reversible(int i) => east>0; // Scenario assignment only
        public float Gap(int i) => Wide(i)?WideGap:NormalGap;
        public float Post(int i)
        {
            float x=1.57f;
            for(int k=0;k<i;k++) x+=Body+Gap(k);
            return east*x;
        }
        public float Lane(int i) => (Post(i)+Post(i+1))*.5f;
        public float Z => side*GateZ;
    }
    public static readonly Bank[] Banks={new Bank(1,1),new Bank(1,-1),new Bank(-1,-1),new Bank(-1,1)};

    public readonly struct Item
    {
        public readonly string title, prompt, reason;
        public readonly Vector2 stop, look;
        public readonly bool flag;
        public Item(string name,float x,float z,float tx,float tz,bool issue,string question,string why)
        {
            title=name; stop=new Vector2(x,z); look=new Vector2(tx,tz);
            flag=issue; prompt=question; reason=why;
        }
    }
    public sealed class Zone
    {
        public readonly string title, info;
        public readonly int side;
        public readonly Vector2 start;
        public readonly float yaw;
        public readonly Item[] items;
        public Zone(string name,string summary,int end,Vector2 spawn,float heading,params Item[] checks)
        { title=name;info=summary;side=end;start=spawn;yaw=heading;items=checks; }
        public PatrolSession Session()
        {
            return new PatrolSession(Array.ConvertAll(items,x=>x.flag));
        }
    }

    public static readonly Zone[] Zones={
        new Zone("A / B  北厅","非付费区   ·   安检与进站",1,new Vector2(3.86f,29.9f),180,
            new Item("A 口明装售票机",9.25f,28,11.5f,28,false,
                "三台终端均显示购票界面，机身编号与记录相符。","画面和台账一致，本次观察未发现差异。"),
            new Item("A 口通道安检",5.6f,31.6f,6.4f,34,true,
                "安检通道显示屏仍有画面，但时间戳已停止更新。","静止画面不能证明数据仍在更新，应标记复核。"),
            new Item("北厅宽通道",3.38f,23.95f,2.18f,21,false,
                "宽通道入口可见，模拟状态为开放，通行区无堆物。","通道标识和模拟状态相符。")),
        new Zone("C / D  南厅","非付费区   ·   出站与导向",-1,new Vector2(-3.92f,-30),0,
            new Item("C 口出站导向",-5,-25,-5,-21,false,
                "西湖方向的出口标志与站内模拟导向图一致。","标识和本次场景的方向说明一致。"),
            new Item("南厅客服中心",.95f,-23.25f,0,-21,true,
                "服务窗边的乘客信息屏显示离线，旧画面仍然可见。","需核实信息屏状态，不能只凭有画面判断在线。"),
            new Item("D 口售票区",9,-28,11.6f,-28,true,
                "终端 D02 显示暂停服务，模拟台账仍显示运行中。","现场显示与记录不一致，应交由工作人员复核。")),
        new Zone("中央付费区","楼扶梯   ·   垂梯与光影长廊",0,new Vector2(-5.85f,16.64f),180,
            new Item("楼梯与扶手",-4.62f,14.3f,-2.3f,14,true,
                "巡检记录中有一段扶手被临时遮挡，无法辨认其状态。","证据不完整，不能直接给出正常结论。"),
            new Item("中央立柱屏",-2.7f,0,0,0,false,
                "柱面屏与两侧长屏播放同一主题，采集时间连续。","本次模拟记录未显示播放中断。"),
            new Item("无障碍垂梯",4.65f,-4.3f,4.2f,-1.48f,false,
                "呼梯面板前可通行，楼层显示与站厅层一致。","当前观察范围内未见标识矛盾或障碍。"))
    };

    public readonly struct Block
    {
        public readonly Rect area;
        public readonly string label;
        public Block(float x,float z,float w,float d,string n)
        { area=new Rect(x-w/2,z-d/2,w,d);label=n; }
        public bool Intersects(Vector2 p,float r)
        {
            float dx=Mathf.Max(0,Mathf.Abs(p.x-area.center.x)-area.width/2);
            float dz=Mathf.Max(0,Mathf.Abs(p.y-area.center.y)-area.height/2);
            return dx*dx+dz*dz < r*r;
        }
    }
    public readonly List<Block> blocks=new List<Block>();
    public ConcoursePlan()
    {
        foreach(float z in Columns) blocks.Add(new Block(0,z,1.16f,1.16f,"柱体"));
        blocks.Add(new Block(4.2f,0,2.7f,2.85f,"垂梯"));
        foreach(int s in new[]{1,-1}){
            blocks.Add(new Block(0,s*GateZ,24,1.66f,"闸机分区"));
            blocks.Add(new Block(0,s*GateZ,2.94f,2.8f,"客服中心"));
            blocks.Add(new Block(0,s*11.25f,5.72f,8.6f,"楼扶梯"));
            blocks.Add(new Block(11.42f,s*28,1.1f,4.45f,"售票机"));
            blocks.Add(new Block(-11.64f,s*27,.72f,3.4f,"乘客服务台"));
            blocks.Add(new Block(0,s*36.3f,8.1f,3.4f,"端墙"));
            foreach(int a in new[]{-1,1}){
                blocks.Add(new Block(a*10.65f,s*36.3f,2.7f,3.4f,"通道侧墙"));
                if(s==1 || a==1) blocks.Add(new Block(a*6.36f,s*34,3.25f,2.65f,"安检区"));
                blocks.Add(new Block(a*11.77f,s*5,.46f,1.4f,"设施箱"));
            }
        }
    }
    public string Contact(Vector2 p,float margin=RoverRadius)
    {
        if(Mathf.Abs(p.x)>WallX-margin-.14f || Mathf.Abs(p.y)>EndZ-margin-.15f)return "站厅边界";
        foreach(var b in blocks)if(b.Intersects(p,margin))return b.label;
        return null;
    }

    // Swept tests prevent large frame intervals from skipping railings.
    public bool Clear(Vector2 a,Vector2 b,float r=RoverRadius)
    {
        int steps=Mathf.Max(1,Mathf.CeilToInt(Vector2.Distance(a,b)/.12f));
        for(int i=0;i<=steps;i++)if(Contact(Vector2.Lerp(a,b,(float)i/steps),r)!=null)return false;
        return true;
    }

    const int W=97,H=305;
    const float Pitch=.25f;
    readonly bool[] passable=new bool[W*H];
    bool baked;
    Block? activeEvent;
    public void SetEvent(Block? next){
        if(!activeEvent.HasValue && !next.HasValue)return;
        if(activeEvent.HasValue)blocks.Remove(activeEvent.Value);
        activeEvent=next;
        if(next.HasValue)blocks.Add(next.Value);
        baked=false;
    }
    static Vector2 Cell(int index) => new Vector2(index%W*Pitch-WallX,index/W*Pitch-EndZ);
    int Nearest(Vector2 p)
    {
        int closest=-1;
        float dist=10;
        int center=Mathf.RoundToInt((p.y+EndZ)/Pitch)*W+Mathf.RoundToInt((p.x+WallX)/Pitch);
        for(int i=-4;i<=4;i++)for(int j=-4;j<=4;j++){
            int k=center+i*W+j;
            if(k<0 || k>=passable.Length || !passable[k])continue;
            float d=(Cell(k)-p).sqrMagnitude;
            if(d<dist && Clear(p,Cell(k))) { closest=k;dist=d; }
        }
        return closest;
    }
    // Uniform-cost flood on a clearance grid, followed by line-of-sight smoothing.
    public List<Vector2> Route(Vector2 start,Vector2 goal)
    {
        var result=new List<Vector2>();
        if(Contact(start)!=null || Contact(goal)!=null)return result;
        if(Clear(start,goal,RoverRadius+.08f)){result.Add(goal);return result;}
        if(!baked){
            for(int i=0;i<passable.Length;i++)passable[i]=Contact(Cell(i),RoverRadius+.14f)==null;
            baked=true;
        }
        int from=Nearest(start),to=Nearest(goal);
        if(from<0 || to<0)return result;
        var prev=new int[passable.Length];
        var queue=new Queue<int>();
        prev[from]=from;queue.Enqueue(from);
        var offsets=new[]{1,-1,W,-W};
        while(queue.Count>0 && prev[to]==0){
            int cur=queue.Dequeue();
            foreach(int off in offsets){
                int k=cur+off;
                if(prev[k]!=0 || !passable[k])continue;
                prev[k]=cur;queue.Enqueue(k);
            }
        }
        if(prev[to]==0)return result;
        var reversed=new List<Vector2>{goal};
        for(int k=to;;k=prev[k]){reversed.Add(Cell(k));if(k==from)break;}
        Vector2 cursor=start;
        for(int end=reversed.Count-1;end>=0;){
            int j=0;
            while(j<end && !Clear(cursor,reversed[j],RoverRadius+.055f))j++;
            cursor=reversed[j];result.Add(cursor);end=j-1;
        }
        return result;
    }
}
