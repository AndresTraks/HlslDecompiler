uint layerCount;

SamplerState s;
Texture2DArray layers;

struct PS_IN
{
	float3 texcoord : TEXCOORD;
	uint sv_coverage : SV_Coverage;
};

float4 main(PS_IN i) : SV_Target
{
	float4 t0 = 0;
	for (uint t1 = 0; t1 < layerCount; t1++) {
		float4 t2 = layers.SampleLevel(s, float3(i.texcoord.xy, (float)t1), 0);
		if (t2.w == 0) {
			continue;
		}
		t0 = t2 * (1 - t0.w) + t0;
		if (t0.w > 0.990000010) {
			break;
		}
	}
	if (i.sv_coverage == 0 || t0.w < 0.00999999978) {
		discard;
	}
	return t0;
}
