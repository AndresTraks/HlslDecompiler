cbuffer cb : register(b0)
{
	float2 texel;
};

SamplerState s;
Texture2D<float> tex;

float4 main(float2 texcoord : TEXCOORD) : SV_Target
{
	float4 o;

	float4 r0;
	float4 r1;
	float4 r2;
	r0.xy = texcoord.xy + -(texel.xy);
	r0.x = tex.Sample(s, r0.xy);
	r0.yzw = float3(0, 0, 1);
	r0.x = min(r0.x, 1);
	r1 = texel.xyxy * float4(0, -1, 1, -1) + texcoord.xyxy;
	r2.x = tex.Sample(s, r1.xy);
	r2.yzw = float3(0, 0, 1);
	r1.x = tex.Sample(s, r1.zw);
	r1.yzw = float3(0, 0, 1);
	r0.x = min(r0.x, r2.x);
	r0.x = min(r1.x, r0.x);
	r1 = texel.xyxy * float4(-1, 0, 1, 0) + texcoord.xyxy;
	r2.x = tex.Sample(s, r1.xy);
	r2.yzw = float3(0, 0, 1);
	r1.x = tex.Sample(s, r1.zw);
	r1.yzw = float3(0, 0, 1);
	r0.x = min(r0.x, r2.x);
	r2.x = tex.Sample(s, texcoord.xy);
	r2.yzw = float3(0, 0, 1);
	r0.x = min(r0.x, r2.x);
	r0.x = min(r1.x, r0.x);
	r1 = texel.xyxy * float4(-1, 1, 0, 1) + texcoord.xyxy;
	r2.x = tex.Sample(s, r1.xy);
	r2.yzw = float3(0, 0, 1);
	r1.x = tex.Sample(s, r1.zw);
	r1.yzw = float3(0, 0, 1);
	r0.x = min(r0.x, r2.x);
	r0.x = min(r1.x, r0.x);
	r0.yz = texcoord.xy + texel.xy;
	r1.x = tex.Sample(s, r0.yz);
	r1.yzw = float3(0, 0, 1);
	o = min(r0.x, r1.x);

	return o;
}
