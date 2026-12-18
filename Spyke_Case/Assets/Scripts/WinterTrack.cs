using UnityEngine;
using static FactoryMesh;

// The moving deck repeats after four slats. Fixed rails remain on the floor.
public sealed class WinterTrack : MonoBehaviour
{
    const float Pitch=.295f, Period=Pitch*4;
    static Mesh deck;
    Transform surface;
    float offset;

    void Start()
    {
        if(!deck){
            var m=new FactoryMesh();
            for(int i=-24;i<=24;i++){
                float x=i*Pitch;
                m.Box(x,-.022f,0,.279f,.042f,1.11f,Hex(0x233856),.011f);
                m.Box(x-.127f,.001f,0,.012f,.005f,1.06f,Hex(0x526783));
                foreach(int side in new[]{-1,1}){
                    m.Box(x,.003f,.465f*side,.19f,.009f,.027f,Hex(0x557698),.003f);
                    if(i%4!=0)continue;
                    for(int j=0;j<2;j++)
                        m.Box(x+j*.174f,.009f,side*.074f,.225f,.012f,.062f,
                              j==0?Hex(0xb5faff):Hex(0x5999bd),.005f,-side*42);
                }
            }
            deck=m.Finish("Sleigh conveyor slats");
        }
        surface=FactoryArt.Place(transform,deck,FactoryArt.FinishMaterial()).transform;
        surface.SetPositionAndRotation(new Vector3(0,0,-9.10f),Quaternion.identity);
    }

    // Use the same update clock, pause state and speed as the moving groups.
    void Update()
    {
        var belt=ConveyorBelt.Instance;
        if(!belt || belt.TrackSpeed==0)return;
        offset=Mathf.Repeat(offset+belt.TrackSpeed*Time.deltaTime,Period);
        surface.position=new Vector3(-offset,0,-9.10f);
    }
}