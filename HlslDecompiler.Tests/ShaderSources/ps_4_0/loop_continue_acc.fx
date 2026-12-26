float4 weights;

SamplerState samp;
Texture2D source;

float4 main(float2 texcoord : TEXCOORD) : SV_Target
{
	float3 t0 = 0;
	float t1 = 0;
	[loop]
	for (int t2 = 0; t2 < 8; t2++) {
		float3 t3 = source.SampleLevel(samp, (float)t2 * weights.zw + texcoord, 0).xyz;
		float3 t4 = t3 * weights.x + t0;
		if (t3.x < weights.y) {
			t0 = t4;
			continue;
		}
		t0 = t4;
		t1++;
	}
	return float4(t0 / max(t1, 1), t1);
}
