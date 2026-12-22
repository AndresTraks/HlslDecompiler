cbuffer C : register(b0)
{
	float2 center;
	float strength;
	float vignette;
};

SamplerState s;
Texture2D src;

struct PS_IN
{
	float4 sv_position : SV_Position;
	float2 texcoord : TEXCOORD;
};

float4 main(PS_IN i) : SV_Target
{
	float2 t0 = i.texcoord - center;
	float t1 = -dot(t0, t0) * vignette + 1;
	float t2 = src.Sample(s, -t0 * strength + i.texcoord).z;
	float t3 = src.Sample(s, i.texcoord).y;
	float t4 = src.Sample(s, t0 * strength + i.texcoord).x;
	return float4(float3(t4, t3, t2) * t1, 1);
}
