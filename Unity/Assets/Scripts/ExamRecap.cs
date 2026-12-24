using UnityEngine;

// Read the current set from the original observation post. Rehearsal does not
// submit answers to PatrolSession and cannot change the exported assessment.
public partial class MetroDemo
{
    int comparison=-1,example;
    InspectionSet previewSet;
    static readonly string[] examples={"1   正常","2   异常一","3   异常二"};
    void CompareAt(int index,int state){
        comparison=(index+9)%9;
        example=state;
        int bit=1<<comparison;
        previewSet=new InspectionSet(state==0?0:bit,state==2?bit:0);
        hall.evidence.Show(previewSet);
    }
    void CloseComparison(){
        comparison=-1;
        previewSet=null;
        hall.evidence.Show(InspectionSet.Practice);
    }
    void ComparisonInput(){
        if(Input.GetKeyDown(KeyCode.Escape)||Input.GetKeyDown(KeyCode.J)){CloseComparison();return;}
        if(Input.GetKeyDown(KeyCode.LeftArrow))CompareAt(comparison-1,example);
        if(Input.GetKeyDown(KeyCode.RightArrow))CompareAt(comparison+1,example);
        for(int i=0;i<3;i++)if(Input.GetKeyDown(KeyCode.Alpha1+i))CompareAt(comparison,i);
    }
    ConcoursePlan.Item ExamplePoint=>previewSet.At(comparison/3,comparison%3);
    void ComparisonCamera(){
        hall.rig.Frame(hall.rover.body,ConcoursePlan.Zones[comparison/3],ExamplePoint,0,false,true,false);
    }
    void ComparisonUI(){
        var t=ExamplePoint;
        Plate(45,70,507,671);
        Label(82,97,435,$"异常对照    /    模拟现场      {comparison+1:D2}  ·  09",18,Accent);
        Label(81,141,440,t.title,31,Paper,54,true);
        for(int i=0;i<9;i++)Box(82+i*48,211,41,4,i==comparison?Accent:HallKit.RGB("395865"));
        Label(82,230,431,t.prompt,21,Paper,97);
        for(int i=0;i<3;i++){
            if(Button(82+146*i,336,137,examples[i],i==example)){CompareAt(comparison,i);return;}
        }
        Label(82,410,430,t.flag?"判读依据    /    待复核":"判读依据    /    一致",18,t.flag?Warning:Accent);
        Label(82,451,428,t.reason,23,Paper,90,true);
        if(Button(82,566,208,"←   上一处")){CompareAt(comparison-1,example);return;}
        if(Button(304,566,208,"下一处   →")){CompareAt(comparison+1,example);return;}
        if(Button(82,638,430,"返回首页    Esc"))CloseComparison();
        Label(82,692,435,"仅供对照学习，不计入考核成绩。",16,Soft);
    }

    int recap=-1,repeated,mastered;
    bool drilling;
    bool? retryAnswer;
    string retryNote="";
    void OpenRecap(int index,bool drill=false){
        recap=index;
        drilling=drill;
        retryAnswer=null;
    }
    void StartCorrection(){
        repeated=mastered=0;
        int first=exam.rows.FindIndex(r=>r.answer!=r.point.flag);
        if(first>=0)OpenRecap(first,true);
    }
    void Retry(bool answer){
        if(!drilling || retryAnswer.HasValue || recap<0)return;
        retryAnswer=answer;
        repeated++;
        if(answer==exam.rows[recap].point.flag)mastered++;
    }
    void NextError(){
        if(!retryAnswer.HasValue)return;
        int next=exam.rows.FindIndex(recap+1,r=>r.answer!=r.point.flag);
        if(next>=0)OpenRecap(next,true);
        else{
            retryNote=$"本轮错题再练答对 {mastered} / {repeated} 项，保留原始成绩。";
            recap=-1;
        }
    }
    void RecapInput(){
        if(Input.GetKeyDown(KeyCode.Escape)){recap=-1;return;}
        if(drilling){
            if(Input.GetKeyDown(KeyCode.Return))NextError();
            else if(Input.GetKeyDown(KeyCode.Alpha1))Retry(false);
            else if(Input.GetKeyDown(KeyCode.Alpha2))Retry(true);
        }else{
            if(Input.GetKeyDown(KeyCode.LeftArrow))OpenRecap((recap+exam.rows.Count-1)%exam.rows.Count);
            if(Input.GetKeyDown(KeyCode.RightArrow))OpenRecap((recap+1)%exam.rows.Count);
        }
    }
    void RecapCamera(){
        var row=exam.rows[recap];
        hall.rig.Frame(hall.rover.body,ConcoursePlan.Zones[row.zone],row.point,0,false,true,false);
    }
    void RecapUI(){
        var row=exam.rows[recap];
        var t=row.point;
        Plate(45,70,507,671);
        string heading=drilling?"错题再练":"设备状态回看";
        Label(82,98,436,$"{heading}    /    0{recap+1}    ·    {row.flow}",17,Accent);
        Label(82,150,436,t.title,32,Paper,55,true);
        Box(82,224,429,1,Soft);
        Label(82,240,429,t.prompt,22,Paper,106);
        if(drilling && !retryAnswer.HasValue){
            Label(82,366,432,"根据右侧模拟现场重新判断。",18,Soft);
            if(Button(82,435,430,"1     信息一致"))Retry(false);
            else if(Button(82,498,430,"2     标为待复核"))Retry(true);
            Label(82,578,430,"再练仅用于复习，不修改首次判断。",17,Soft);
        }else{
            bool flag=drilling?retryAnswer.Value:row.answer;
            string answer=flag?"待复核":"一致";
            string expected=t.flag?"待复核":"一致";
            string label=drilling?"本次判断":"首次判断";
            Label(82,353,435,$"{label}    {answer}       参考    {expected}",19,flag==t.flag?Accent:Warning);
            Label(82,402,431,t.reason,22,Paper,95,true);
            if(drilling){
                if(Button(82,545,430,"继续    Enter",true)){NextError();return;}
            }else{
                if(Button(82,545,205,"←    上一项"))OpenRecap((recap+exam.rows.Count-1)%exam.rows.Count);
                if(Button(307,545,205,"下一项    →"))OpenRecap((recap+1)%exam.rows.Count);
            }
        }
        if(Button(82,646,430,"返回成绩单    Esc"))recap=-1;
        Plate(1050,28,354,47);
        Label(1068,33,329,"本场设备状态重现   /   模拟场景",17,Soft);
    }
}
