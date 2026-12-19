float4 weights;

SamplerState samp;
Texture2D source;

float4 main(float2 texcoord : TEXCOORD) : SV_Target
{
	int t0 = 0;
	float4 t1 = 0;
	while (t0 < 8) {
		float3 t2 = source.SampleLevel(samp, (float)t0 * weights.zw + texcoord, 0).xyz;
		float3 t3 = t2 * weights.x + t1.xyz;
		if (t2.x < weights.y) {
			t0 = t0 + 1;
			t1.xyz = t3;
			continue;
		}
		t0 = t0 + 1;
		t1 = float4(t3, t1.w + 1);
	}
	return float4(t1.xyz / max(t1.w, 1), t1.w);
}
