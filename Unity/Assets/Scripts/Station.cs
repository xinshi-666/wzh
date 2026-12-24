using System.Collections.Generic;
using UnityEngine;
using static ConcoursePlan;

public sealed class Station
{
    public readonly ConcoursePlan plan=new ConcoursePlan();
    public readonly HallKit kit;
    public readonly PatrolRover rover;
    public readonly StationEvidence evidence;
    public readonly PassengerFlow crowd;
    public readonly StationCamera rig;
    public readonly HallEvent sceneEvent;
    public readonly List<Vector2> route=new List<Vector2>();
    public Zone zone { get; private set; }
    public string blocked {get;private set;}
    public bool assisted {get;private set;}
    public float distanceTravelled {get;private set;}
    public float speed {get;private set;}
    public Vector2 Position => Flat(rover.body.position);
    public Vector2 Facing => Flat(rover.body.forward);
    Vector2 goal,pathOrigin;
    public static Vector3 World(Vector2 v)=>new Vector3(v.x,0,v.y);
    public static Vector2 Flat(Vector3 v)=>new Vector2(v.x,v.z);
    public float Remaining => (Position-goal).magnitude;
    public float Bearing => Angle(goal-Position);
    public float Angle(Vector2 d)=>Vector3.SignedAngle(rover.body.forward,World(d),Vector3.up);

    public Station(Transform parent,Font font)
    {
        kit=new HallKit(parent,font);
        new Longxiangqiao(kit);
        evidence=new StationEvidence(kit);
        rover=new PatrolRover(kit);
        crowd=new PassengerFlow(kit);
        sceneEvent=new HallEvent(kit,crowd,plan);
        rig=new StationCamera(plan);
        Place(0);
    }
    public void Place(int index)
    {
        zone=Zones[index];
        rover.body.SetPositionAndRotation(World(zone.start),Quaternion.Euler(0,zone.yaw,0));
        distanceTravelled=0;
        SetTarget(0);
    }
    public void SetTarget(int index)
    {
        Stop();
        goal=zone.items[index].stop;
        Guide();
    }
    void Guide()
    {
        pathOrigin=Position;route.Clear();
        route.AddRange(plan.Route(Position,goal));
    }
    public void Stop()
    {
        assisted=false;speed=0;blocked="";
    }
    public void TogglePilot()
    {
        if(assisted || Remaining<.32f){Stop();return;}
        Guide();assisted=route.Count>0;
        if(!assisted)blocked="位置受限，请先手动移开";
    }
    public void Move(float drive,float steer,float dt)
    {
        if(drive!=0 || steer!=0)assisted=false;
        if(!assisted && Vector2.Distance(Position,pathOrigin)>.46f)Guide();
        int steps=Mathf.Max(1,Mathf.CeilToInt(dt/.033f));
        for(int i=0;i<steps;i++)Step(drive,steer,dt/steps);
    }
    void Step(float drive,float steer,float dt)
    {
        blocked="";
        float target=drive*1.9f;
        float turn=steer*99f*dt;
        if(assisted){
            if(Remaining<=.24f){Stop();return;}
            if(route.Count>1 && Vector2.Distance(route[0],Position)<.04f)route.RemoveAt(0);
            var delta=route[0]-Position;
            float bearing=Angle(delta);
            turn=Mathf.Clamp(bearing,-130*dt,130*dt);
            target=Mathf.Abs(bearing)>2?0:Mathf.Min(1.7f,delta.magnitude/dt);
        }
        rover.body.Rotate(Vector3.up,turn,Space.World);
        speed=assisted?target:Mathf.MoveTowards(speed,target,dt*(drive==0?6f:3f));
        float travel=speed*dt;
        Vector2 proposed=Position+Facing*travel;
        var contact=plan.Contact(proposed);
        if(contact!=null || (travel!=0 && crowd.Occupied(World(proposed),World(Facing)*speed))){
            blocked=contact==null?"前方有乘客，正在让行":"已停车  ·  "+contact;
            speed=travel=0;
            if(contact!=null && assisted)Stop();
        }else{
            rover.body.position=World(proposed);
            distanceTravelled+=Mathf.Abs(travel);
        }
        rover.Roll(travel,turn);
    }
}
