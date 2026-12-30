SamplerState lin;
Texture2D tex;

float4 main(float2 texcoord : TEXCOORD) : SV_Target
{
	float4 t0 = 0;
	[unroll]
	for (int i = -3; i < 4; i++) {
		t0 += tex.Sample(lin, texcoord, int2(0, i));
	}
	float4 t1 = 0;
	[unroll]
	for (int j = -2; j < 3; j++) {
		t1 += tex.SampleLevel(lin, texcoord, 1, int2(2 * j, 0));
	}
	return 0.142857149 * t0 + 0.200000003 * t1;
}
