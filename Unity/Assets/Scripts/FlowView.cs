using UnityEngine;

public partial class MetroDemo
{
    // Fixed observation cameras, independent of the training task and its score.
    bool watch,freeze;
    int focus,oldDensity;
    static readonly string[] stops={"安检排队","自助购票","进站验票","出站验票"};
    static readonly string[] captions={
        "排队放置行李，通过安检门后在另一端取回。",
        "购买单程票的乘客在售票机前停留，使用乘车码的乘客直接前往闸机。",
        "验票成功后闸门打开，前一位乘客通过后再放行下一位。",
        "出站客流从付费区向外通行，与演示中的进站客流分开。"
    };
    static readonly Vector3[] cameras={
        new(9.05f,2.58f,36.69f),new(8.28f,1.86f,27.36f),
        new(5.09f,2.38f,23.93f),new(-5.14f,2.28f,17.81f)
    };
    static readonly Vector3[] look={
        new(6.48f,1.17f,34.89f),new(10.63f,1.27f,29.53f),
        new(7.69f,1.02f,21.32f),new(-7.52f,1,20.55f)
    };
    void StartWatch(){
        oldDensity=hall.crowd.Density;
        watch=true;freeze=false;focus=0;
        hall.crowd.Set(2);
    }
    void EndWatch(){
        watch=false;hall.crowd.Set(oldDensity);
    }
    void WatchInput(float dt){
        if(Input.GetKeyDown(KeyCode.Escape)||Input.GetKeyDown(KeyCode.C)){EndWatch();return;}
        for(int i=0;i<4;i++)if(Input.GetKeyDown(KeyCode.Alpha1+i))focus=i;
        if(Input.GetKeyDown(KeyCode.Space))freeze=!freeze;
        if(Input.GetKeyDown(KeyCode.P))hall.crowd.Set(hall.crowd.Density==1?2:1);
        if(!freeze)hall.crowd.Tick(dt,hall.rover.body.position);
    }
    void WatchUI(){
        var flow=hall.crowd;
        Plate(35,34,939,82);
        for(int i=0;i<4;i++)
            if(Button(54+i*226,51,213,$"{i+1}    {stops[i]}",focus==i))focus=i;
        if(Button(1220,50,180,"返回   Esc")){EndWatch();return;}
        Plate(35,641,1368,136);
        Label(60,655,877,captions[focus],21,Paper,44,true);
        Label(60,709,896,$"全站模拟累计     安检 {flow.Screened}     购票 {flow.Sold}     进闸 {flow.Entries}     出闸 {flow.Exits}     /     切换客流后重置",17,Soft);
        if(Button(991,688,192,flow.Mode+"   P"))flow.Set(flow.Density==1?2:1);
        if(Button(1199,688,177,freeze?"继续    空格":"暂停    空格"))freeze=!freeze;
    }
}
