float4 parallax;

SamplerState samp;
Texture2D heightMap;
Texture2D albedoMap;

struct PS_IN
{
	float4 sv_position : SV_Position;
	float2 texcoord : TEXCOORD;
	float3 texcoord1 : TEXCOORD1;
};

float4 main(PS_IN i) : SV_Target
{
	float2 t0 = normalize(i.texcoord1).xy * parallax.x / max(abs(normalize(i.texcoord1).z), 0.00100000005) / parallax.y;
	float2 t1 = ddx(i.texcoord);
	float2 t2 = ddy(i.texcoord);
	float t3 = 1 / parallax.y;
	float t4 = heightMap.SampleGrad(samp, i.texcoord, t1, t2).x;
	float t5 = 1;
	float2 t6 = i.texcoord;
	for (int t7 = 0; t7 < 16; t7 = t7 + 1) {
		if (t4 >= t5) {
			break;
		}
		t6 = t6 - t0;
		t4 = heightMap.SampleGrad(samp, t6, t1, t2).x;
		t5 = t5 - t3;
	}
	return albedoMap.Sample(samp, t6) * saturate(t5);
}
