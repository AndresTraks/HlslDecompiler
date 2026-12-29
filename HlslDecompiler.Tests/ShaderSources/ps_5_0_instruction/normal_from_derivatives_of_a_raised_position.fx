float scale;

SamplerState s;
Texture2D height;

struct PS_IN
{
	float2 texcoord : TEXCOORD;
	float3 texcoord1 : TEXCOORD1;
};

float4 main(PS_IN i) : SV_Target
{
	float4 o;

	float4 r0;
	float3 r1;
	float3 r2;
	r0.yz = float2(0, 0);
	r0.w = height.Sample(s, i.texcoord.xy).x;
	r0.x = r0.w * scale;
	r0.yzw = r0.xyz + i.texcoord1.yzx;
	r1 = ddy_fine(r0.zwy);
	r0.yzw = ddx_fine(r0.yzw);
	r2 = r0.yzw * r1.xyz;
	r0.yzw = r1.zxy * r0.zwy + -(r2.xyz);
	r1.x = dot(r0.yzw, r0.yzw);
	r1.x = rsqrt(r1.x);
	r0.yzw = r0.yzw * r1.xxx;
	o.xyz = r0.yzw * float3(0.5, 0.5, 0.5) + float3(0.5, 0.5, 0.5);
	r0.y = ddx(r0.x);
	r0.x = ddy(r0.x);
	o.w = abs(r0.x) + abs(r0.y);

	return o;
}
