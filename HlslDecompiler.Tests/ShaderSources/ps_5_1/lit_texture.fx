cbuffer Light : register(b0)
{
	float3 direction;
	float ambient;
};

SamplerState aniso;
Texture2D albedo;

struct PS_IN
{
	float2 texcoord : TEXCOORD;
	float3 normal : NORMAL;
};

float4 main(PS_IN i) : SV_Target
{
	float t0 = saturate(dot(normalize(i.normal), -direction)) + ambient;
	float4 t1 = albedo.Sample(aniso, i.texcoord);
	return float4(t0 * t1.xyz, t1.w);
}
