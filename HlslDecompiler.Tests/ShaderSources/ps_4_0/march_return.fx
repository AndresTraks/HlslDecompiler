float4 limits;

SamplerState samp;
Texture2D heights;

float4 main(float2 texcoord : TEXCOORD) : SV_Target
{
	float2 t0 = texcoord;
	float t1 = 0;
	for (int t2 = 0; t2 < 16; t2 = t2 + 1) {
		float t3 = heights.SampleLevel(samp, t0, 0).x;
		t1 = t1 + t3 * limits.x;
		if (limits.y < t1) return float4(t1, (float)t2, 1, 1);
		t0 = t0 + limits.zw;
	}
	return float4(t1, 16, 0, 1);
}
