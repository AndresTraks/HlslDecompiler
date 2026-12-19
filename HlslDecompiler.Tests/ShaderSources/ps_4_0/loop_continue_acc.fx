float4 weights;

SamplerState samp;
Texture2D source;

float4 main(float2 texcoord : TEXCOORD) : SV_Target
{
	int t0 = 0;
	float3 t1 = 0;
	float t2 = 0;
	while (t0 < 8) {
		float3 t3 = source.SampleLevel(samp, (float)t0 * weights.zw + texcoord, 0).xyz;
		float3 t4 = t3 * weights.x + t1;
		if (t3.x < weights.y) {
			t0 = t0 + 1;
			t1 = t4;
			continue;
		}
		t0 = t0 + 1;
		t1 = t4;
		t2 = t2 + 1;
	}
	return float4(t1 / max(t2, 1), t2);
}
