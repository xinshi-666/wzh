using UnityEngine;
using static HallKit;
using static UnityEngine.PrimitiveType;

// Generic demonstrator. No proprietary device drawings or kinematics are assumed.
public sealed class PatrolRover
{
    public const int RoverLayer=12;
    public readonly Transform body;
    public readonly Transform laser, head, mast, collar;
    public Transform FrontWheel => wheels[3];
    public Transform FrontLamp {get; private set;}
    public Transform Lens {get; private set;}
    readonly Transform[] wheels=new Transform[4];
    readonly HallKit kit;

    public PatrolRover(HallKit k)
    {
        kit=k;
        body=Node(k.root,"巡检机器人 · 示意");
        k.Shadow(body,1.94f,2.04f);
        // Layered bumper and service hatches with recessed running gear.
        Shell("17232E",.177f,.17f,.81f,.918f);
        Shell("E3E6E5",.347f,.26f,.796f,.9f);
        Shell("182B37",.51f,.091f,.78f,.876f);
        Shell("EAEFEF",.615f,.164f,.767f,.846f);
        Shell("9CAEB6",.703f,.03f,.692f,.782f);

        int i=0;
        foreach(int a in new[]{-1,1}){
            foreach(int s in new[]{-1,1}){
                var pivot=Node(body,"Drive wheel",a*.363f,.165f,s*.29f);
                wheels[i++]=pivot;
                Wheel(pivot,"11191E",0,.334f,.142f);
                Wheel(pivot,Steel,-a*.084f,.113f,.047f);
                Wheel(pivot,"24394B",-a*.074f,.206f,.016f);
                Wheel(pivot,Edge,-a*.085f,.134f,.018f);
                Wheel(pivot,Steel,-a*.102f,.094f,.021f);
                Wheel(pivot,Charcoal,-a*.112f,.056f,.017f);
                Wheel(pivot,"11191E",a*.074f,.253f,.018f);
                for(int j=0;j<12;j++){
                    float theta=j*30*Mathf.Deg2Rad;
                    k.Part(pivot,"Tyre groove","27343B",a*.071f,
                        Mathf.Sin(theta)*.152f,Mathf.Cos(theta)*.152f,.005f,.009f,.023f)
                        .localRotation=Quaternion.Euler(-j*30,0,0);
                }
                Wheel(pivot,"35434E",a*.064f,.274f,.032f);
                Wheel(pivot,"B8C9CF",a*.081f,.196f,.028f);
                Wheel(pivot,"1B2C38",a*.097f,.101f,.017f);
                for(int j=0;j<5;j++){
                    float r=j*2*Mathf.PI/5;
                    k.Part(pivot,"Bolt",Charcoal,a*.097f,Mathf.Sin(r)*.075f,Mathf.Cos(r)*.075f,.012f,.025f,.025f,Sphere);
                }
            }
            k.Part(body,"Side seam",Edge,.396f*a,.403f,0,.006f,.12f,.238f);
            k.Part(body,"Side cover","E8EEEE",.401f*a,.402f,0,.007f,.106f,.22f);
            k.Part(body,"Reflector",a>0?White:Red,0,.532f,.453f*a,.433f,.026f,.009f,Cube,Glow);
            var panel=k.Part(body,"Panel",Black,0,.358f,.454f*a,.479f,.159f,.015f);
            if(a>0)FrontLamp=panel;
            for(int j=-2;j<=2;j++)
                k.Part(body,"Panel light",j<2?"2CF1D3":Edge,.075f*j,.361f,.467f*a,.053f,.047f,.01f,Cube,Glow);
            k.Part(body,"Side LED","1AE4DE",a*.395f,.51f,0,.01f,.029f,.54f,Cube,Glow);
            k.Part(body,"Sensor strip",Black,a*.382f,.614f,0,.018f,.088f,.315f);
            for(int m=-2;m<=2;m++)k.Part(body,"Vent",Steel,a*.392f,.614f,.047f*m,.009f,.064f,.013f);
        }
        k.Part(body,"Safety stop",Yellow,.19f,.731f,-.225f,.112f,.034f,.112f,Cylinder);
        k.Part(body,"Stop cap","DD2540",.19f,.766f,-.225f,.087f,.043f,.087f,Cylinder);
        collar=Node(body,"Mount",0,.75f,0);
        k.Part(collar,"Collar",Charcoal,0,0,0,.36f,.094f,.36f,Cylinder);
        for(int n=0;n<8;n++){
            float angle=n*Mathf.PI*.25f;
            k.Part(collar,"Fastener",Steel,.145f*Mathf.Cos(angle),.048f,.145f*Mathf.Sin(angle),.017f,.007f,.017f,Cylinder,Metal);
        }
        mast=Node(body,"Support",0,.889f,0);
        k.Part(mast,"Mast",Steel,0,0,0,.183f,.27f,.183f,Cylinder,Metal);
        k.Part(mast,"Seal",Edge,0,-.068f,0,.204f,.047f,.204f,Cylinder,Metal);
        k.Part(mast,"Ring","16D4CF",0,.071f,0,.193f,.014f,.193f,Cylinder,Glow);
        head=Node(body,"Optical assembly",0,1.147f,0);
        k.Part(head,"Gimbal",Black,0,-.134f,0,.29f,.081f,.29f,Cylinder);
        k.Part(head,"Dome","E6ECEE",0,0,0,.665f,.344f,.474f,Sphere);
        k.Part(head,"Optics",Black,0,-.003f,.098f,.604f,.279f,.378f,Sphere);
        k.Part(head,"Rear insert",Charcoal,0,.008f,-.205f,.31f,.103f,.072f,Sphere);
        k.Part(head,"Status strip","18EBE5",0,.008f,-.24f,.197f,.02f,.013f,Cube,Glow);
        foreach(int s in new[]{-1,1}){
            k.Part(head,"Lens housing",Steel,s*.124f,.001f,.249f,.147f,.147f,.084f,Sphere,Metal);
            k.Part(head,"Lens",Black,s*.124f,.001f,.277f,.12f,.12f,.055f,Sphere);
            var glass=k.Part(head,"Lens coat","164F82",s*.124f,.001f,.302f,.074f,.074f,.012f,Sphere);
            if(s>0)Lens=glass;
            k.Part(head,"Catchlight","7FCEEB",s*.124f-.017f,.014f,.31f,.02f,.02f,.006f,Sphere,Glow);
        }
        laser=Node(body,"Rotating rangefinder",0,1.355f,0);
        k.Part(laser,"Rotor",Black,0,0,0,.241f,.085f,.241f,Cylinder);
        k.Part(laser,"Cover",White,0,.052f,0,.257f,.035f,.257f,Cylinder);
        k.Part(laser,"Scanner",Green,0,0,.12f,.074f,.028f,.007f,Cube,Glow);
        foreach(Transform t in body.GetComponentsInChildren<Transform>())
            if(t.gameObject.layer!=Contacts)t.gameObject.layer=RoverLayer;
    }

    // The cutaway only runs on the separate teaching model.
    public void Explode(float amount)
    {
        laser.localPosition=Vector3.up*(1.355f+.63f*amount);
        head.localPosition=Vector3.up*(1.147f+.424f*amount);
        mast.localPosition=Vector3.up*(.889f+.202f*amount);
        collar.localPosition=Vector3.up*(.75f+.078f*amount);
        for(int i=0;i<4;i++)wheels[i].localPosition=new Vector3(
            (i<2?-1:1)*(.363f+.31f*amount),.165f,(i%2==0?-1:1)*.29f);
    }

    void Wheel(Transform t,string color,float offset,float w,float h)
    {
        kit.Part(t,"Hub",color,offset,0,0,w,h,w,Cylinder,Metal).localRotation=Quaternion.Euler(0,0,90);
    }
    void Shell(string color,float y,float height,float w,float d)
    {
        const float bend=.22f;
        kit.Part(body,"Shell",color,0,y,0,w-bend,height,d);
        kit.Part(body,"Shell",color,0,y,0,w,height,d-bend);
        foreach(int x in new[]{-1,1})foreach(int z in new[]{-1,1})
            kit.Part(body,"Rounded corner",color,x*(w-bend)*.5f,y,z*(d-bend)*.5f,bend,height,bend,Cylinder);
    }
    public void Roll(float meters,float turn)
    {
        for(int i=0;i<wheels.Length;i++){
            float travel=meters+(i<2?1:-1)*turn*Mathf.Deg2Rad*.363f;
            wheels[i].Rotate(Vector3.right,travel/.165f*Mathf.Rad2Deg,Space.Self);
        }
    }
    public void Scan(float dt){laser.Rotate(0,180*dt,0);}
}
