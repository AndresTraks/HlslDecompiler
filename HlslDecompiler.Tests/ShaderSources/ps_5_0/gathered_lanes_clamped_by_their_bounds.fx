cbuffer C : register(b0)
{
	float2 texel;
	float sharpness;
};

SamplerState s;
Texture2D tex;

float4 main(float2 texcoord : TEXCOORD) : SV_Target
{
	float4 t0 = tex.Gather(s, texcoord).wxyz;
	float4 t1 = tex.GatherBlue(s, texcoord);
	float4 t2 = tex.GatherGreen(s, texcoord);
	float3 t3 = tex.Sample(s, texcoord).xyz;
	return float4(clamp((t3.x - (0.25 * t0.y + 0.25 * t0.z + 0.25 * t0.w + 0.25 * t0.x)) * sharpness + t3.x, min(min(t0.x, t0.w), min(t0.y, t0.z)), max(max(t0.x, t0.w), max(t0.y, t0.z))), clamp((t3.y - (0.25 * t2.x + 0.25 * t2.y + 0.25 * t2.z + 0.25 * t2.w)) * sharpness + t3.y, min(min(t2.x, t2.y), min(t2.z, t2.w)), max(max(t2.x, t2.y), max(t2.z, t2.w))), clamp((t3.z - (0.25 * t1.x + 0.25 * t1.y + 0.25 * t1.z + 0.25 * t1.w)) * sharpness + t3.z, min(min(t1.x, t1.y), min(t1.z, t1.w)), max(max(t1.x, t1.y), max(t1.z, t1.w))), 1);
}
