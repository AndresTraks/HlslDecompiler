cbuffer C : register(b0)
{
	float2 tileScale;
	float layerCount;
};

SamplerState s;
Texture2DArray atlas;

struct PS_IN
{
	float4 sv_position : SV_Position;
	float3 texcoord : TEXCOORD;
};

float4 main(PS_IN i) : SV_Target
{
	float4 o;

	float3 r0;
	float3 r1;
	float3 r2;
	r0.x = floor(i.texcoord.z);
	r0.x = max(r0.x, 0);
	r0.y = layerCount + -1;
	r0.z = min(r0.y, r0.x);
	r1.xy = frac(i.texcoord.xy);
	r0.xy = r1.xy * tileScale.xy;
	r1 = ddx(i.texcoord.xyx);
	r1 = r1.xyz * tileScale.xyx;
	r2 = ddy(i.texcoord.xyx);
	r2 = r2.xyz * tileScale.xyx;
	o = atlas.SampleGrad(s, r0.xyz, r1.xyz, r2.xyz);

	return o;
}
