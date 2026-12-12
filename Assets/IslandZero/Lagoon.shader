Shader "IslandZero/Lagoon" {
Properties { _Noise ("Noise",2D)="white" {} _Sea ("Sea",Float)=0 }
SubShader { Tags {"RenderPipeline"="UniversalPipeline" "Queue"="Geometry+50"}
Pass { Cull Off
HLSLPROGRAM
#pragma vertex vert
#pragma fragment frag
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
sampler2D _Noise;
float _Sea;
struct V {float4 pos:SV_POSITION;float3 p:TEXCOORD0;};
V vert(float4 pos:POSITION){V o;o.p=TransformObjectToWorld(pos.xyz);if(_Sea<.5)o.p+=_WorldSpaceCameraPos;o.pos=TransformWorldToHClip(o.p);return o;}
float n(float2 uv){return tex2D(_Noise,uv).r;}
half4 frag(V i):SV_Target{
float3 d=normalize(i.p-_WorldSpaceCameraPos);
float3 sun=normalize(float3(-.53,.39,.84));
float3 haze=float3(.88,.91,.83);
float time=_Time.y*.009;
if(_Sea<.5){
float2 uv=d.xz/(max(.03,d.y)+.12)*.125+time*.09;
float cloud=smoothstep(.52,.76,n(uv)*.7+n(uv*2.9)*.3)*smoothstep(.03,.3,d.y);
float s=saturate(dot(d,sun));
float3 c=lerp(haze,float3(.075,.38,.71),saturate(pow(max(0,d.y),.56)*1.38));
c=lerp(c,float3(1,.97,.91),cloud*.88);
return half4(c+float3(1,.76,.4)*(.38*pow(s,8)+.9*pow(s,88)+2*smoothstep(.9996,.9998,s)),1);
}
float2 p=i.p.xz;
float dist=length(p);
float w=n(p*float2(.04,.16)+time)+n(p*float2(.08,.21)-time);
float3 water=lerp(float3(.025,.62,.51),float3(.016,.16,.26),smoothstep(148,187,dist+w*4));
water+=.17*(w-1)+.5*smoothstep(1.44,1.68,w);
water=lerp(water,haze,.54*pow(1-saturate(-d.y),6)+.4*smoothstep(180,370,length(i.p-_WorldSpaceCameraPos)));
water=lerp(water,float3(.91,1,.88),.81*(1-smoothstep(0,.85,abs(dist-149.5+w*.9+sin(time*120)*.52))));
return half4(water,1);
}
ENDHLSL
}
}
}
