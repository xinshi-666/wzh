using UnityEngine;

// Original procedural illustration for the LED surfaces. No scraped artwork.
static class WestLake
{
    const int W=1024,H=256;
    public static Texture2D Paint()
    {
        var canvas=new Texture2D(W,H,TextureFormat.RGB24,true);
        var pixels=new Color32[W*H];
        Color sky=HallKit.RGB("87D9DB"),mist=HallKit.RGB("FFEBCA"),front=HallKit.RGB("135163");
        Color sun=HallKit.RGB("FFAC6A"),far=HallKit.RGB("81B7BB"),middle=HallKit.RGB("438899");
        var rand=new System.Random(721);
        for(int x=0;x<W;x++){
            float r=x/(float)W;
            float ridge1=125+24*Mathf.Sin(r*23)+39*Mathf.PerlinNoise(r*11,2.5f);
            float ridge2=107+12*Mathf.Sin(r*30+2)+28*Mathf.PerlinNoise(r*22,3);
            float ridge3=91+9*Mathf.Sin(r*40)+22*Mathf.PerlinNoise(r*15,12);
            for(int y=0;y<H;y++){
                Color col=Color.Lerp(mist,sky,(y-114)/135f);
                if((x-347)*(x-347)+(y-179)*(y-179)<28*28)col=sun;
                if(y<ridge1)col=Color.Lerp(far,mist,(ridge1-y)*.014f);
                if(y<ridge2)col=Color.Lerp(middle,mist,(ridge2-y)*.013f);
                if(y<ridge3)col=Color.Lerp(front,sky,(ridge3-y)*.015f);
                if(y<87){
                    float grain=Mathf.PerlinNoise(r*30+y*.07f,y*1.4f);
                    col=Color.Lerp(front,sky,y/95f+grain*.29f);
                    if(Mathf.Abs(x-347)<grain*45 && grain>.49f)col=Color.Lerp(col,mist,.82f);
                }
                pixels[x+y*W]=col;
            }
        }
        void Fill(int x,int y,int w,int h,Color c)
        {
            for(int i=x;i<x+w;i++)for(int j=y;j<y+h;j++)
                if(i>=0 && i<W && j>=0 && j<H)pixels[i+W*j]=c;
        }
        // Five-storey pagoda, pavilion eaves, distant causeway and water ripples.
        for(int i=0;i<5;i++){
            int w=27-i*3,y=106+i*14;
            Fill(734-w/2,y,w,13,front);
            for(int j=-w;j<=w;j++)Fill(734+j,y+11+Mathf.RoundToInt(Mathf.Pow((float)j/w,4)*4),1,4,front);
            for(int j=-1;j<=1;j++)Fill(733+j*5,y+5,2,4,mist);
        }
        Fill(733,174,2,15,front);
        for(int x=558;x<903;x++){
            int y=78+(int)(12*Mathf.Sin((x-558)*Mathf.PI/345));
            Fill(x,y,1,3,front);
            if(x%20==0)Fill(x,y-7,2,8,front);
        }
        for(int i=0;i<135;i++)Fill(rand.Next(W),rand.Next(57),rand.Next(3,18),1,sky);
        canvas.SetPixels32(pixels);canvas.Apply(true,true);
        canvas.wrapMode=TextureWrapMode.Clamp;
        return canvas;
    }
}
