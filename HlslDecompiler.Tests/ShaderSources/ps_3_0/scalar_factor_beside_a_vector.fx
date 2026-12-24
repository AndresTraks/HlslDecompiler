float4 p;
sampler2D t;

float4 main(float2 texcoord : TEXCOORD) : COLOR
{
	float4 t0 = tex2D(t, texcoord);
	float t1 = dot(float3(0.298999995, 0.587000012, 0.114000000), t0.xyz);
	return float4(t1 >= p.x ? p.z >= t1 ? t0.xyz : lerp(t0.xyz, 1, p.w) : t0.xyz * p.y, t0.w);
}
