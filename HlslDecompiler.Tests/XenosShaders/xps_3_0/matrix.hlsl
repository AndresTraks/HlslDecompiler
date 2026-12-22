float4x4 m;
float3x3 n;

float4 main(float4 texcoord : TEXCOORD) : COLOR
{
	float4 t0 = mul(texcoord, m);
	float3 t1 = mul(texcoord.xyz, n);
	return float4(t0.xy + t1.xy, t0.z + t1.z, t0.w);
}
