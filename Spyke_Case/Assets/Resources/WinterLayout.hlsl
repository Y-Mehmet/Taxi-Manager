#ifndef WINTER_LAYOUT_INCLUDED
#define WINTER_LAYOUT_INCLUDED
float4 _WinterLayout;
float3 WinterPosition(float3 p)
{
    // Only frame the main orthographic play view, never the shadow atlas.
    if(unity_OrthoParams.y<4.0 || unity_OrthoParams.w<.5) return p;
    // Move each model as a unit across the lane boundary. The shared floor
    // mesh is at the world origin, so use its vertex coordinates instead.
    float3 origin=TransformObjectToWorld(float3(0,0,0));
    float z=dot(origin,origin)>.0001?origin.z:p.z;
    // Keep the moving lower conveyor and its raycast targets in the same space.
    if(origin.z<-8.38) return p;
    float t=smoothstep(1.60,2.34,z);
    // Only the combined scenery mesh may compress outside the seven playable columns.
    float side=dot(origin,origin)<.0001 ? sign(p.x)*max(0,abs(p.x)-3.62)*_WinterLayout.x : 0;
    p.x-=lerp(side,p.x*_WinterLayout.z,t);
    p.z-=max(0,p.z-_WinterLayout.w)*_WinterLayout.y;
    p.y*=1-t*_WinterLayout.z;
    return p;
}
#endif