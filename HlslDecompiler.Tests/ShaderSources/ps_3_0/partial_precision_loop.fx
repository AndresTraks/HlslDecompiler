float4 k;
sampler2D s0;

float4 main(float2 texcoord : TEXCOORD) : COLOR
{
	half4 t0 = 0;
	[loop]
	for (int i = 0; i < 4; i++) {
		t0 += tex2D(s0, i * k.xy + texcoord) * k.z;
	}
	return t0;
}
