float4 params;
sampler2D s0;

float4 main(float2 texcoord : TEXCOORD) : COLOR
{
	float t0 = 0;
	float4 t1 = 0;
	[loop]
	for (int i = 0; i < 12 && t0 < params.x; i++) {
		t1 += tex2Dlod(s0, float4(t0 * params.zw + texcoord, 0, 0));
		t0 += params.y;
	}
	return t1;
}
