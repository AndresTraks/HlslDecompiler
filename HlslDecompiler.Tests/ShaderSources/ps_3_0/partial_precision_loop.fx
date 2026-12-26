float4 k;
sampler2D s0;

float4 main(float2 texcoord : TEXCOORD) : COLOR
{
	half4 t0 = 0;
	[loop]
	for (int t1 = 0; t1 < 4; t1++) {
		t0 += tex2D(s0, t1 * k.xy + texcoord) * k.z;
	}
	return t0;
}
