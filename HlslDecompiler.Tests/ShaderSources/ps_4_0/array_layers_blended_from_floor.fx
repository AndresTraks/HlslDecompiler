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
	float t0 = clamp(i.texcoord.z, 0, layerCount - 1);
	float t1 = floor(t0);
	float t2 = t1 + 1;
	float4 t3 = layers.Sample(s, float3(i.texcoord.xy, t1));
	float4 t4 = layers.Sample(s, float3(i.texcoord.xy, t2));
	return lerp(t3, t4, t0 - t1);
}
