cbuffer C : register(b0)
{
	float2 texel;
	float sharpness;
};

SamplerState s;
Texture2D tex;

float4 main(float2 texcoord : TEXCOORD) : SV_Target
{
	float4 t0 = tex.Gather(s, texcoord);
	float4 t1 = tex.GatherBlue(s, texcoord);
	float4 t2 = tex.GatherGreen(s, texcoord);
	float3 t3 = tex.Sample(s, texcoord).xyz;
	return float4(clamp((t3.x - dot(t0, (float4)0.25)) * sharpness + t3.x, min(min(t0.x, t0.y), min(t0.z, t0.w)), max(max(t0.x, t0.y), max(t0.z, t0.w))), clamp((t3.y - dot(t2, (float4)0.25)) * sharpness + t3.y, min(min(t2.x, t2.y), min(t2.z, t2.w)), max(max(t2.x, t2.y), max(t2.z, t2.w))), clamp((t3.z - dot(t1, (float4)0.25)) * sharpness + t3.z, min(min(t1.x, t1.y), min(t1.z, t1.w)), max(max(t1.x, t1.y), max(t1.z, t1.w))), 1);
}
