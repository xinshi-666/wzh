using UnityEngine;
using UnityEditor;
using System;

public static class ValidateStation
{
    static int count;
    static void Check(bool result,string message)
    {
        if(!result)throw new Exception("Concourse check failed: "+message);
        count++;
    }

    [MenuItem("Patrol/Validate Longxiangqiao layout")]
    public static void Run()
    {
        count=0;
        var plan=new ConcoursePlan();
        int lanes=0,wide=0,reversible=0;
        foreach(var b in ConcoursePlan.Banks){
            for(int i=0;i<b.Count;i++){
                lanes++; if(b.Wide(i))wide++; if(b.Reversible(i))reversible++;
                Check(Mathf.Abs(b.Post(i+1)-b.Post(i))>b.Gap(i),b.Letter+" clearance");
                Check(Mathf.Abs(b.Lane(i))<11,b.Letter+" outside hall");
                Check(!plan.Clear(new Vector2(b.Lane(i),b.Z-2),new Vector2(b.Lane(i),b.Z+2)),"fare boundary");
            }
        }
        Check(lanes==38 && wide==6 && reversible==18,"lane inventory");
        Check(ConcoursePlan.Columns.Length==9,"media columns");
        foreach(var z in ConcoursePlan.Zones){
            var state=z.Session();
            state.Begin();
            var start=z.start;
            foreach(var t in z.items){
                var path=plan.Route(start,t.stop);
                Check(path.Count>0,z.title+" unreachable "+t.title);
                foreach(var p in path){
                    Check(plan.Clear(start,p),t.title+" motion collision");
                    start=p;
                }
                Check(start==t.stop && state.Observe(state.Completed,0),t.title+" target");
                Check(!state.Submit(!t.flag) && state.Submit(t.flag),t.title+" review");
            }
            Check(state.State==PatrolSession.Phase.Finished,z.title+" end state");
            Check(plan.Route(start,z.start).Count>0,z.title+" return");
        }
        Check(plan.Route(ConcoursePlan.Zones[0].start,ConcoursePlan.Zones[1].start).Count==0,"unpaid areas isolated");
        Check(!plan.Clear(new Vector2(-4,10),new Vector2(4,10)),"stairs");
        Check(!plan.Clear(new Vector2(4,3),new Vector2(4,-3)),"lift");
        Check(!plan.Clear(new Vector2(-2,0),new Vector2(2,0)),"column");
        Check(!plan.Clear(new Vector2(8,28),new Vector2(11.5f,28)),"ticket machine");
        Debug.Log("CONCOURSE_CHECKS_OK "+count);
    }
}
