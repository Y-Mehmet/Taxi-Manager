using UnityEngine;
using UnityEngine.UI;

// Pooled in trail coordinates so the snow stays behind when the runners move.
internal sealed class RunnerSnow
{
    struct Puff
    {
        public Image image;
        public Vector2 origin, velocity;
        public float age, life;
    }
    readonly Puff[] pool = new Puff[28];
    int next;
    float carry;
    Vector2 last;
    bool moving;

    public RunnerSnow(RectTransform route)
    {
        for(int i=0;i<pool.Length;i++){
            float diameter=6+i*7%11;
            var dot=YuleUI.Pic(route,"Pearl",0,0,diameter,diameter,0);
            dot.enabled=false;
            pool[i].image=dot;
        }
    }

    public void Tick(Vector2 tail,float facing,float strength,float dt)
    {
        if(strength>.045f){
            if(!moving)last=tail;
            carry+=Mathf.Min(dt,.06f)*(34+strength*38);
            int count=(int)carry;
            carry-=count;
            for(int i=0;i<count;i++){
                int k=next;
                next=(next+1)%pool.Length;
                ref Puff p=ref pool[k];
                p.image.enabled=true;
                p.age=0;
                p.life=.24f+.018f*(k*7%11);
                p.origin=Vector2.Lerp(last,tail,(i+1f)/count);
                p.velocity=new Vector2(-facing*(73+13*(k*5%13)),50+18*(k*3%11));
            }
            last=tail;
            moving=true;
        }else{
            moving=false;
            carry=0;
        }
        for(int i=0;i<pool.Length;i++){
            ref Puff p=ref pool[i];
            if(!p.image.enabled)continue;
            float age=p.age;
            float t=age/p.life;
            if(t>=1){p.image.enabled=false;continue;}
            var tr=p.image.rectTransform;
            tr.anchoredPosition=p.origin+p.velocity*age+Vector2.down*(460*age*age);
            tr.localScale=Vector3.one*(1-.69f*t);
            p.image.color=new Color(.95f,1,1,1-t*t);
            p.age+=dt;
        }
    }
}