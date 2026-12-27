cbuffer C : register(b0)
{
	float layerCount;
};

SamplerState s;
Texture2DArray layers;

struct PS_IN
{
	float4 sv_position : SV_Position;
	float3 texcoord : TEXCOORD;
};

float4 main(PS_IN i) : SV_Target
{
	float4 o;

	float2 r0;
	float4 r1;
	float4 r2;
	r0.x = layerCount + -1;
	r0.y = max(i.texcoord.z, 0);
	r0.x = min(r0.x, r0.y);
	r1.x = floor(r0.x);
	r0.x = r0.x + -(r1.x);
	r1.w = r1.x + 1;
	r1.yz = i.texcoord.xy;
	r2 = layers.Sample(s, r1.yzw);
	r1 = layers.Sample(s, r1.yzx);
	r2 = -(r1) + r2;
	o = r0.x * r2 + r1;

	return o;
}
