float4 k;
float4 k2;
sampler2D s0;

float4 main(float2 texcoord : TEXCOORD) : COLOR
{
	half4 t0 = tex2D(s0, texcoord);
	half4 t1 = t0 * k;
	return float4(t1.xyz * k2.xyz + t0.xyz, t1.w);
}
