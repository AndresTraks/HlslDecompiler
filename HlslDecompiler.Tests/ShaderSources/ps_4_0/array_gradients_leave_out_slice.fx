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
	return atlas.SampleGrad(s, float3(frac(i.texcoord.xy) * tileScale, clamp(floor(i.texcoord.z), 0, layerCount - 1)), ddx(i.texcoord.xy) * tileScale, ddy(i.texcoord.xy) * tileScale);
}
