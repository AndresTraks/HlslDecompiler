cbuffer C : register(b0)
{
	int steps;
	float threshold;
	float2 dir;
};

SamplerState s;
Texture2D t;

float4 main(float2 texcoord : TEXCOORD) : SV_Target
{
	float4 t0 = 0;
	for (int i = 0; i < steps; i++) {
		float4 t2 = t.SampleLevel(s, (float)i * dir + texcoord, 0);
		if (t2.w < 0.00999999978) {
			continue;
		}
		t0 = t2 * (1 - t0.w) + t0;
		if (threshold < t0.w) {
			break;
		}
	}
	return t0;
}
